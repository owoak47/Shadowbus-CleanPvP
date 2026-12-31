using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Threading;
using Shadowbus.Server.Core;

namespace Shadowbus.Server.Network
{
    /// <summary>
    /// Zero-firewall automatic outbound TCP tunnel using Windows built-in OpenSSH (ssh.exe).
    /// Supports either a private LAN/VPS relay (e.g. Raspberry Pi) when configured in [AutoTunnel],
    /// or automatic fallback to Pinggy (tcp@a.pinggy.io:443).
    /// </summary>
    internal static class AutoTunnel
    {
        private static readonly object SyncLock = new object();
        private static readonly Regex EndpointRegex = new Regex(
            @"tcp://([a-zA-Z0-9\.-]+):(\d+)",
            RegexOptions.Compiled);

        private static Process _process;
        public static string PublicHost { get; private set; }
        public static int PublicPort { get; private set; }
        public static bool IsRunning => _process != null && !_process.HasExited;

        private static string ResolveSshPath()
        {
            // 32-bit WOW64 processes (like Shadowverse) redirect System32 -> SysWOW64,
            // where 64-bit OpenSSH does not exist. Use Sysnative first!
            string sshPath = @"C:\Windows\Sysnative\OpenSSH\ssh.exe";
            if (!System.IO.File.Exists(sshPath))
            {
                sshPath = @"C:\Windows\System32\OpenSSH\ssh.exe";
                if (!System.IO.File.Exists(sshPath))
                    sshPath = "ssh.exe";
            }
            return sshPath;
        }

        private static string QueryPublicIpViaRelay(string sshPath, string sshTarget)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = sshPath,
                    Arguments = $"-o BatchMode=yes -o StrictHostKeyChecking=no -o ConnectTimeout=4 {sshTarget} \"curl -s --max-time 4 https://api.ipify.org\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (var proc = Process.Start(psi))
                {
                    if (proc == null)
                        return null;
                    string output = proc.StandardOutput.ReadToEnd().Trim();
                    proc.WaitForExit(5000);
                    if (!string.IsNullOrWhiteSpace(output) && output.Length <= 64 && !output.Contains(" "))
                    {
                        return output;
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Logger.LogWarning($"[AutoTunnel] Failed to auto-detect public IP via relay: {ex.Message}");
            }
            return null;
        }

        private static bool TryStartPrivateRelayLocked(
            ServerConfig config,
            string sshPath,
            int localPort,
            out string publicHost,
            out int publicPort)
        {
            publicHost = null;
            publicPort = 0;

            string sshTarget = config.TunnelSshTarget.Trim();
            int remoteBindPort = config.TunnelRemoteBindPort > 0 ? config.TunnelRemoteBindPort : 29601;
            int extPort = config.TunnelPublicPort > 0 ? config.TunnelPublicPort : 29600;

            string resolvedHost = !string.IsNullOrWhiteSpace(config.TunnelPublicHost)
                ? config.TunnelPublicHost.Trim()
                : QueryPublicIpViaRelay(sshPath, sshTarget);

            if (string.IsNullOrWhiteSpace(resolvedHost))
            {
                Plugin.Logger.LogWarning("[AutoTunnel] Private relay configured, but could not resolve PublicHost.");
                return false;
            }

            var psi = new ProcessStartInfo
            {
                FileName = sshPath,
                Arguments = $"-N -R 127.0.0.1:{remoteBindPort}:127.0.0.1:{localPort} -o BatchMode=yes -o StrictHostKeyChecking=no -o ExitOnForwardFailure=yes -o ServerAliveInterval=10 -o ServerAliveCountMax=3 {sshTarget}",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true
            };

            var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
            string lastErr = null;
            proc.ErrorDataReceived += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(e.Data))
                    lastErr = e.Data;
            };

            if (!proc.Start())
            {
                proc.Dispose();
                return false;
            }

            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            // Wait briefly to confirm SSH authenticated and bound the remote port cleanly.
            if (proc.WaitForExit(700))
            {
                Plugin.Logger.LogWarning($"[AutoTunnel] Private relay SSH exited immediately (code={proc.ExitCode}): {lastErr}");
                proc.Dispose();
                return false;
            }

            _process = proc;
            PublicHost = resolvedHost;
            PublicPort = extPort;
            publicHost = resolvedHost;
            publicPort = extPort;
            Plugin.Logger.LogInfo($"[AutoTunnel] Private Pi relay active: {resolvedHost}:{extPort} -> {sshTarget} (127.0.0.1:{remoteBindPort}) -> 127.0.0.1:{localPort}");
            return true;
        }

        public static bool TryStart(ServerConfig config, int localPort, out string publicHost, out int publicPort, int timeoutMs = 8000)
        {
            publicHost = null;
            publicPort = 0;

            lock (SyncLock)
            {
                StopLocked();

                try
                {
                    string sshPath = ResolveSshPath();

                    if (config != null && !string.IsNullOrWhiteSpace(config.TunnelSshTarget))
                    {
                        if (TryStartPrivateRelayLocked(config, sshPath, localPort, out publicHost, out publicPort))
                            return true;
                        Plugin.Logger.LogWarning("[AutoTunnel] Private relay failed; falling back to Pinggy.");
                    }

                    var psi = new ProcessStartInfo
                    {
                        FileName = sshPath,
                        Arguments = $"-p 443 -R0:127.0.0.1:{localPort} -o StrictHostKeyChecking=no -o UserKnownHostsFile=NUL -o ServerAliveInterval=10 -o ServerAliveCountMax=3 tcp@a.pinggy.io",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        RedirectStandardInput = true
                    };

                    var proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                    var foundEvent = new ManualResetEventSlim(false);
                    string foundHost = null;
                    int foundPort = 0;

                    DataReceivedEventHandler handler = (sender, e) =>
                    {
                        if (string.IsNullOrEmpty(e.Data) || foundEvent.IsSet)
                            return;
                        Match m = EndpointRegex.Match(e.Data);
                        if (m.Success && int.TryParse(m.Groups[2].Value, out int parsedPort))
                        {
                            foundHost = m.Groups[1].Value;
                            foundPort = parsedPort;
                            foundEvent.Set();
                        }
                    };

                    proc.OutputDataReceived += handler;
                    proc.ErrorDataReceived += handler;

                    if (!proc.Start())
                    {
                        proc.Dispose();
                        return false;
                    }

                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();

                    if (foundEvent.Wait(timeoutMs) && !string.IsNullOrEmpty(foundHost) && foundPort > 0)
                    {
                        _process = proc;
                        PublicHost = foundHost;
                        PublicPort = foundPort;
                        publicHost = foundHost;
                        publicPort = foundPort;
                        Plugin.Logger.LogInfo($"[AutoTunnel] Active public endpoint: {foundHost}:{foundPort} -> 127.0.0.1:{localPort}");
                        return true;
                    }

                    Plugin.Logger.LogWarning("[AutoTunnel] Timed out waiting for public tunnel endpoint; falling back to local/LAN IP.");
                    try { if (!proc.HasExited) proc.Kill(); } catch { }
                    proc.Dispose();
                    return false;
                }
                catch (Exception ex)
                {
                    Plugin.Logger.LogWarning($"[AutoTunnel] Could not start built-in SSH tunnel ({ex.Message}); falling back to local/LAN IP.");
                    return false;
                }
            }
        }

        public static void Stop()
        {
            lock (SyncLock)
            {
                StopLocked();
            }
        }

        private static void StopLocked()
        {
            PublicHost = null;
            PublicPort = 0;
            if (_process != null)
            {
                try
                {
                    if (!_process.HasExited)
                    {
                        _process.Kill();
                    }
                }
                catch { }
                try { _process.Dispose(); } catch { }
                _process = null;
                Plugin.Logger.LogInfo("[AutoTunnel] Tunnel stopped.");
            }
        }
    }
}
