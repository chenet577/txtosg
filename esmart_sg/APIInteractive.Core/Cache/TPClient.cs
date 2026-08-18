using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using APIInteractive.Core.Tool;

namespace APIInteractive.Core.Cache
{
    public class TPClient
    {
        public static WebClientHelper webClient;

        public static void TPInstall()
        {
            webClient = new WebClientHelper();
        }
    }
}
