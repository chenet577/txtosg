using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Net;
using System.Net.Http;
using Newtonsoft.Json;

namespace APIInteractive.Core.Models
{
    public class ApiResult
    {
        public int code { set; get; }
        public object data { set; get; }
        public ApiResult()
        { }
        public ApiResult(int res, object obj = null)
        {
            code = res;
            data = obj;
        }

        public HttpResponseMessage GetResult()
        {
            var ar = Newtonsoft.Json.JsonConvert.SerializeObject(this);
            HttpResponseMessage rt = new HttpResponseMessage { Content = new StringContent(ar, Encoding.GetEncoding("UTF-8"), "application/json") };
            return rt;
        }
    }
}
