using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using APIInteractive.Core;
using NewLife.Log;
using NewLife.Security;
using NewLife.Threading;

using System.Diagnostics;
using NewLife;
using NewLife.Agent;
using NewLife.Net;

namespace APIInteractiveProgram
{
    class Program
    {
        static void Main(string[] args)
       {
            var cfg = APIISetting.Current;
            if (cfg.service == true)
            {
                XTrace.UseConsole();
                var ts = new TXService();
                ts.Main(args);
            }
            else
            {
                var svr = new DataCenter();

                svr.Start();
                Console.ReadKey(false);
            }

        }
    }

    class TXService : ServiceBase
    {
        #region 属性
        private static DataCenter _ser;
        #endregion

        #region 构造
        public TXService()
        {
            ServiceName = "longgang";
            DisplayName = "龙港-队列";
            
            var ser = NewLife.Agent.Setting.Current;
            ser.ServiceName = ServiceName;
            ser.DisplayName = DisplayName;
            ser.Description = "龙港数据推送到上海三高远传表平台"; // 服务描述
            ser.Save();
        }
        #endregion

        protected override void StartWork(String reason)
        {

            var svr = new DataCenter();

            _ser = svr;
            _ser.Start();

            base.StartWork(reason);
        }

        protected override void StopWork(String reason)
        {
            _ser.Stop();
            _ser = null;
            base.StopWork(reason);
        }
    }
}
