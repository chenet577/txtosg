using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Net;
using System.IO;
using Newtonsoft.Json;
using APIInteractive.Core.Tool;
using APIInteractive.Core.Models;
using APIInteractive.Core.Cache;

namespace APIInteractive.Core
{
    public class ApiRequest
    {
        public bool Login(/*string name, string pass*/)
        {
            var cfg = APIISetting.Current;
            string body = string.Format("Token/Login?username={0}&password={1}", cfg.username, cfg.userpass);

            Encoding enc = Encoding.GetEncoding("UTF-8");
            Byte[] pageData = TPClient.webClient.DownloadData(cfg.url + body);
            string rt = enc.GetString(pageData);

            if (rt == null)
                return false;

            ApiResult result = JsonConvert.DeserializeObject<ApiResult>(rt);
            if (result == null || result.code != 0)
                return false;
            return true;
        }

        public string GetHistory(string url,string body)
        {
            //string body = String.Format("api/APIData/GetDataHistoryByLastTime/{0}?dtStart={1}", "null", cfg.date);

            //Encoding enc = Encoding.GetEncoding("UTF-8");
            //Byte[] pageData = TPClient.webClient.DownloadData(cfg.url + body);
            //string rt = enc.GetString(pageData);

            //if (rt == null)
            //    return null;

            //ApiResult result = JsonConvert.DeserializeObject<ApiResult>(rt);
            //if (result == null || result.result != true)
            //    return null;
            //return result.data.ToString();
            Encoding enc = Encoding.GetEncoding("UTF-8");
            Byte[] pageData = TPClient.webClient.DownloadData(url + body);
            string rt = enc.GetString(pageData);
            
            if (rt == null)
                return null;

            ApiResult result = JsonConvert.DeserializeObject<ApiResult>(rt);
            if (result == null || result.code != 0)
                return null;
            return result.data.ToString();


            //var cfg = APIISetting.Current;
            ////判断时间是否超一天 
            //DateTime dtEnd = DateTime.Now;
            //DateTime dtStart = cfg.date.ToDateTime();
            //TimeSpan ts = dtEnd - dtStart;
            //int sub = ts.Days; //sub就是两天相差的天数
            //if (sub <= 1)
            //{
            //    string body = String.Format("api/APIData/GetDataHistoryByLastTime/{0}?dtStart={1}", "null", cfg.date);

            //    Encoding enc = Encoding.GetEncoding("UTF-8");
            //    Byte[] pageData = TPClient.webClient.DownloadData(cfg.url + body);
            //    string rt = enc.GetString(pageData);

            //    if (rt == null)
            //        return null;

            //    ApiResult result = JsonConvert.DeserializeObject<ApiResult>(rt);
            //    if (result == null || result.result != true)
            //        return null;
            //    return result.data.ToString();
            //}

            //for (var i = 0; i <= sub; i++)
            //{

            //}

            //return null;
        }
    }
}
