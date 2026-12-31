using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Shadowbus.AssetSync
{
    // 憑證只存本機使用者的 Windows DPAPI 密文。配對碼不用於後續登入。
    internal static class PairStore
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Blob { internal int Length; internal IntPtr Data; }
        [DllImport("crypt32.dll", SetLastError=true, CharSet=CharSet.Unicode)]
        private static extern bool CryptProtectData(ref Blob src, string label, IntPtr entropy, IntPtr reserved,
            IntPtr prompt, int flags, out Blob dst);
        [DllImport("crypt32.dll", SetLastError=true)]
        private static extern bool CryptUnprotectData(ref Blob src, IntPtr label, IntPtr entropy, IntPtr reserved,
            IntPtr prompt, int flags, out Blob dst);
        [DllImport("kernel32.dll")] private static extern IntPtr LocalFree(IntPtr value);

        internal static byte[] ConvertBytes(byte[] data, bool protect)
        {
            if (data.Length==0 || data.Length>8192) throw new InvalidDataException();
            Blob src=new Blob {Length=data.Length, Data=Marshal.AllocHGlobal(data.Length)};
            Blob dst=default;
            try
            {
                Marshal.Copy(data,0,src.Data,data.Length);
                IntPtr z=IntPtr.Zero;
                if (!(protect ? CryptProtectData(ref src,"CleanPvP",z,z,z,1,out dst) :
                              CryptUnprotectData(ref src,z,z,z,z,1,out dst)))
                    throw new CryptographicException("無法使用 Windows 使用者保護");
                byte[] result=new byte[dst.Length];
                Marshal.Copy(dst.Data,result,0,dst.Length);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(src.Data);
                if (dst.Data!=IntPtr.Zero) LocalFree(dst.Data);
            }
        }
    }

    internal sealed class AssetLink : IDisposable
    {
        readonly TcpClient tcp;
        readonly SslStream stream;
        public void Dispose() { try { stream?.Dispose(); } finally { tcp?.Close(); } }

        internal static string Hex(byte[] bytes) => BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
        internal static string Hash(byte[] bytes)
        {
            using var hash=SHA256.Create();
            return Hex(hash.ComputeHash(bytes));
        }
        internal static string Token()
        {
            using var rng=RandomNumberGenerator.Create();
            byte[] bytes=new byte[32];
            rng.GetBytes(bytes);
            return Hex(bytes);
        }

        internal static string[] Parse(string text, bool invitation)
        {
            var fields=text.Trim().Split(':');
            if (fields.Length!=4 || fields[0]!="SV7" ||
                !IPAddress.TryParse(fields[1],out var ip) || ip.AddressFamily!=AddressFamily.InterNetwork ||
                ip.ToString()!=fields[1] || ip.GetAddressBytes()[0]!=26 ||
                !Regex.IsMatch(fields[2],@"\A[0-9a-f]{64}\z") ||
                !Regex.IsMatch(fields[3],invitation?@"\A[0-9a-f]{32}\z":@"\A[0-9a-f]{64}\z"))
                throw new FormatException();
            return fields;
        }
        internal static AssetLink Connect(string[] fields)
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus!=OperationalStatus.Up ||
                   (nic.Name+" "+nic.Description).IndexOf("Radmin",StringComparison.OrdinalIgnoreCase)<0) continue;
                foreach (var item in nic.GetIPProperties().UnicastAddresses)
                {
                    var ip=item.Address;
                    if (ip.AddressFamily==AddressFamily.InterNetwork && ip.GetAddressBytes()[0]==26 &&
                        ip.ToString()!=fields[1])
                        return new AssetLink(ip,IPAddress.Parse(fields[1]),29605,fields[2]);
                }
            }
            throw new InvalidOperationException("Radmin");
        }

        // 僅驗證這條私人連線的憑證，絕不變更全域 HTTPS 設定。
        internal AssetLink(IPAddress local,IPAddress remote,int port,string pin)
        {
            tcp=new TcpClient(new IPEndPoint(local,0));
            try
            {
                tcp.SendTimeout=15000;
                tcp.ReceiveTimeout=45000;
                var connection=tcp.BeginConnect(remote,port,null,null);
                using (var wait=connection.AsyncWaitHandle)
                {
                    if (!wait.WaitOne(4500)) throw new TimeoutException();
                    tcp.EndConnect(connection);
                }
                stream=new SslStream(tcp.GetStream(),false,(s,c,chain,errors)=>
                    c!=null && Hash(c.GetRawCertData())==pin);
                stream.AuthenticateAsClient("shadowbus.local",null,SslProtocols.Tls12,false);
            }
            catch { Dispose(); throw; }
        }

        void Send(string line)
        {
            byte[] data=Encoding.ASCII.GetBytes(line+"\n");
            stream.Write(data,0,data.Length);
            stream.Flush();
        }
        internal void Login(string token,string code)
        {
            Send(code==null ? "AUTH "+token : "PAIR "+code+" "+token);
            var reply=new byte[3];
            Read(reply,3);
            if (Encoding.ASCII.GetString(reply)!="OK\n") throw new UnauthorizedAccessException();
        }
        void Read(byte[] data,int length)
        {
            for (int offset=0;offset<length;)
            {
                int count=stream.Read(data,offset,length-offset);
                if (count<=0) throw new EndOfStreamException();
                offset+=count;
            }
        }
        internal void Expect(int size)
        {
            var data=new byte[4];
            Read(data,4);
            if (IPAddress.NetworkToHostOrder(BitConverter.ToInt32(data,0))!=size)
                throw new InvalidDataException("長度不符");
        }
        internal byte[] Index(int size)
        {
            Send("INDEX9");
            Expect(size);
            var data=new byte[size];
            Read(data,size);
            return data;
        }
        internal void Request(IEnumerable<int> ids) => Send("GET9 "+string.Join(" ",ids));
        internal void Download(Stream output,int remaining,byte[] buffer)
        {
            Expect(remaining);
            while(remaining>0)
            {
                int n=Math.Min(remaining,buffer.Length);
                Read(buffer,n);
                output.Write(buffer,0,n);
                remaining-=n;
            }
        }
    }
}

