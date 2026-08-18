using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.ComponentModel;
using NewLife.Net;
using NewLife.Xml;

namespace APIInteractive.Core
{
    /// <summary>设置</summary>
    [XmlConfigFile("Config\\APIISetting.config")]
    public class APIISetting : XmlConfig<APIISetting>
    {
        [Description("连接地址")]
        public String url { get; set; } = "http://59.36.246.10:18889/V1";

        [Description("账号")]
        public String username { get; set; } = "test";

        [Description("密码")]
        public String userpass { get; set; } = "test@123";

        [Description("采集间隔(小时)")]
        public int interval { get; set; } = 12;

        [Description("起始时间")]
        public String dateStart { get; set; } = "2024-09-13 00:00:00";

        [Description("推送服务地址")]
        public String tsurl { get; set; } = "http://59.36.246.10:18889/V1/Collection/UPTranscribeData";

        [Description("时")]
        public int Hour { get; set; } = 07;

        [Description("分")]
        public int Minute { get; set; } = 30;

        [Description("启用")]
        public bool service { get; set; } = false;

        public string dbPath { get; set; } = "MeterData.db"; // 默认值
        #region RabbitMQ 队列配置

        [Description("RabbitMQ主机地址")]
        public String mqHost { get; set; } = "127.0.0.1";

        [Description("RabbitMQ端口")]
        public int mqPort { get; set; } = 5672;

        [Description("RabbitMQ用户名")]
        public String mqUserName { get; set; } = "test";

        [Description("RabbitMQ密码")]
        public String mqPassword { get; set; } = "test@123";

        [Description("RabbitMQ虚拟主机")]
        public String mqVirtualHost { get; set; } = "wz";

        [Description("RabbitMQ队列名称")]
        public String mqQueueName { get; set; } = "LAMS.LGTX";

        #endregion
    }
}
