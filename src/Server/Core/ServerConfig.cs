namespace Shadowbus.Server.Core
{
    /// <summary>
    /// Socket.IO 节点配置
    /// </summary>
    public class ServerConfig
    {
        /// <summary>
        /// Socket.IO listener 绑定地址
        /// </summary>
        public string BindAddress { get; set; } = "0.0.0.0";

        /// <summary>
        /// Socket.IO listener 端口
        /// </summary>
        public int Port { get; set; } = 29600;

        /// <summary>
        /// Engine.IO/Socket.IO HTTP 路径。
        /// </summary>
        public string SocketPath { get; set; } = "/socket.io/";

        /// <summary>
        /// Engine.IO 版本。auto 表示由兼容层选择。
        /// </summary>
        public string EngineIoVersion { get; set; } = "auto";

        /// <summary>
        /// Socket.IO namespace。
        /// </summary>
        public string Namespace { get; set; } = "/";

        /// <summary>
        /// 公布地址（写入房间码）
        /// </summary>
        public string AdvertisedAddress { get; set; } = string.Empty;

        /// <summary>
        /// 私人中繼伺服器 SSH 目標（例如 laga@192.168.1.122）；留空則退回 Pinggy 免費隧道
        /// </summary>
        public string TunnelSshTarget { get; set; } = string.Empty;

        /// <summary>
        /// 私人中繼的對外公網 IP 或 DDNS 網域；留空則透過 SSH 自動偵測公網 IP
        /// </summary>
        public string TunnelPublicHost { get; set; } = string.Empty;

        /// <summary>
        /// 路由器轉發到中繼機的對外 TCP Port（預設 29600）
        /// </summary>
        public int TunnelPublicPort { get; set; } = 29600;

        /// <summary>
        /// 中繼機本地 SSH 反向隧道綁定 Port（預設 29601，由 relay.py 轉發至此）
        /// </summary>
        public int TunnelRemoteBindPort { get; set; } = 29601;

        /// <summary>
        /// 最大连接数
        /// </summary>
        public int MaxConnections { get; set; } = 100;

        /// <summary>
        /// 心跳间隔（秒）
        /// </summary>
        public int HeartbeatInterval { get; set; } = 5;

        /// <summary>
        /// 连接超时（秒）
        /// </summary>
        public int ConnectionTimeout { get; set; } = 30;

        /// <summary>
        /// 房间超时（分钟）
        /// </summary>
        public int RoomTimeout { get; set; } = 60;

        /// <summary>
        /// 对战中断线重连宽限秒数（0 表示断线立刻判负；默认 15 秒）
        /// </summary>
        public int DisconnectGraceSeconds { get; set; } = 15;

        /// <summary>
        /// 详细日志
        /// </summary>
        public bool Verbose { get; set; } = false;

        /// <summary>
        /// 记录所有消息
        /// </summary>
        public bool LogMessages { get; set; } = false;

        /// <summary>
        /// 记录状态变化
        /// </summary>
        public bool LogStateChanges { get; set; } = false;
    }
}
