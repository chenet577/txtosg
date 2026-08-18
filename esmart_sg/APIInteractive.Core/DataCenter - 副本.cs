using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Net;
using System.IO;
using Newtonsoft.Json;
using APIInteractive.Core.Tool;
using APIInteractive.Core.Models;
using NewLife.Log;
using NewLife.Security;
using NewLife.Threading;
using APIInteractive.Core.Cache;
using RestSharp;
using NewLife;
using RabbitMQ.Client;

namespace APIInteractive.Core
{
    public class DataCenter
    {
        public class DT
        {
            public string acquisitionTime { set; get; }
            public string dataCode { set; get; }
            public string dataType { set; get; }
            public string meterNo { set; get; }
            public string monitorData { set; get; }
        }

        public class MTLL
        {
            public string appId { get; set; }
            public string sign { get; set; }
            public string timeStamp { get; set; }
        }

        public class Entryts
        {
            public Int32 pageNum { get; set; }
            public string meterNo { get; set; }
            public Int32 pageSize { get; set; }
        }

        /// <summary>
        /// 水表分页查询结果
        /// </summary>
        public class MeterPageResult
        {
            /// <summary>
            /// 总记录数
            /// </summary>
            public int Total { get; set; }

            /// <summary>
            /// 当前页数据列表
            /// </summary>
            public List<BasicInfo> Rows { get; set; }
        }

        ApiRequest apiRequest = new ApiRequest();
        private TimerX _timer;
        public static bool isRuning = false;
        private DateTime _lastExecutionTime = DateTime.MinValue;
        private readonly object _lockObj = new object();

        public DataCenter()
        {
            TPClient.TPInstall();
        }

        public void Start()
        {
            var cfg = APIISetting.Current;

            // 初始化本地数据库
            MeterDataStore.Init();

            // 停止旧定时器
            Stop();

            // 启动检查定时器：每分钟检查一次
            _timer = new TimerX(obj => { CheckAndExecute(); }, null, 1000, 1000 * 60) { Async = true };

            XTrace.WriteLine("{0}: 数据采集服务已启动，检查间隔: 60秒", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Console.WriteLine("{0}: 数据采集服务已启动，检查间隔: 60秒", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        public void Stop()
        {
            if (_timer != null)
            {
                _timer.Dispose();
                _timer = null;
            }

            isRuning = false;

            XTrace.WriteLine("{0}: 数据采集服务已停止", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            Console.WriteLine("{0}: 数据采集服务已停止", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        }

        /// <summary>
        /// 检查并执行数据采集
        /// </summary>
        private void CheckAndExecute()
        {
            try
            {
                // 防止并发执行
                if (isRuning)
                {
                    XTrace.WriteLine("{0}: 上一次采集任务仍在执行中，跳过本次检查", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    return;
                }

                var cfg = APIISetting.Current;
                DateTime now = DateTime.Now;

                // 计算当前时间是否在配置的执行时间窗口内
                if (IsExecutionTime(now, cfg))
                {
                    // 防止同一分钟内重复执行
                    string currentMinuteKey = now.ToString("yyyy-MM-dd HH:mm");
                    string lastMinuteKey = _lastExecutionTime.ToString("yyyy-MM-dd HH:mm");

                    if (currentMinuteKey != lastMinuteKey)
                    {
                        XTrace.WriteLine("{0}: 触发数据采集任务", now.ToString("yyyy-MM-dd HH:mm:ss"));
                        Console.WriteLine("{0}: 触发数据采集任务", now.ToString("yyyy-MM-dd HH:mm:ss"));

                        // 异步执行采集任务，避免阻塞定时器
                        Task.Run(() => RequestData());
                    }
                }
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
                isRuning = false;
            }
        }

        /// <summary>
        /// 判断当前时间是否为执行时间
        /// </summary>
        private bool IsExecutionTime(DateTime now, APIISetting cfg)
        {
            try
            {
                int currentHour = now.Hour;
                int currentMinute = now.Minute;

                // 检查配置是否有效
                if (cfg.interval <= 0)
                {
                    XTrace.WriteLine("配置错误: interval 必须大于0");
                    return false;
                }

                if (cfg.Hour < 0 || cfg.Hour >= 24)
                {
                    XTrace.WriteLine("配置错误: Hour 必须在 0-23 之间");
                    return false;
                }

                if (cfg.Minute < 0 || cfg.Minute >= 60)
                {
                    XTrace.WriteLine("配置错误: Minute 必须在 0-59 之间");
                    return false;
                }

                // 计算一天内所有需要执行的时间点
                int totalPoints = (int)Math.Ceiling(24.0 / cfg.interval);
                DateTime today = now.Date;

                for (int x = 0; x < totalPoints; x++)
                {
                    double hoursToAdd = cfg.Hour + x * cfg.interval;

                    // 如果小时超过24，跳过（只处理当天）
                    if (hoursToAdd >= 24)
                        break;

                    DateTime targetTime = today.AddHours(hoursToAdd);

                    // 检查小时和分钟是否匹配（秒数忽略）
                    if (currentHour == targetTime.Hour && currentMinute == cfg.Minute)
                    {
                        return true;
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
                return false;
            }
        }

        /// <summary>
        /// 执行数据采集和推送
        /// </summary>
        private void RequestData()
        {
            // 使用锁防止重复执行
            lock (_lockObj)
            {
                if (isRuning)
                    return;
                isRuning = true;
            }

            try
            {
                DateTime startTime = DateTime.Now;
                XTrace.WriteLine("{0}: ========== 开始采集数据 ==========", startTime.ToString("yyyy-MM-dd HH:mm:ss"));
                Console.WriteLine("{0}: ========== 开始采集数据 ==========", startTime.ToString("yyyy-MM-dd HH:mm:ss"));

                var cfg = APIISetting.Current;

                // =============================================
                // 阶段1: 登录获取认证Token
                // =============================================
                string token = GetAuthToken();
                if (string.IsNullOrEmpty(token))
                {
                    throw new Exception("获取Token失败");
                }

                // =============================================
                // 阶段2: 获取所有水表基本信息
                // =============================================
                List<BasicInfo> meterList = GetAllMeters(token);
                if (meterList == null || meterList.Count == 0)
                {
                    XTrace.WriteLine("未获取到水表数据");
                    Console.WriteLine("未获取到水表数据");
                    return;
                }

                XTrace.WriteLine("共获取到 {0} 个水表", meterList.Count);
                Console.WriteLine("共获取到 {0} 个水表", meterList.Count);

                // 每次运行重新写入所有水表基本信息到本地数据库
                MeterDataStore.SaveMeterInfo(meterList);

                // =============================================
                // 阶段3: 执行采集 - 批量获取所有水表的监控数据
                // 水表列表从本地 MeterInfo.db 读取（阶段2已写入）
                // =============================================
                XTrace.WriteLine("--- 阶段3: 批量采集监控数据 ---");
                Console.WriteLine("--- 阶段3: 批量采集监控数据 ---");

                // 从本地数据库获取水表基本信息作为采集源
                List<BasicInfo> dbMeterList = MeterDataStore.GetAllMeterInfos();
                if (dbMeterList == null || dbMeterList.Count == 0)
                {
                    XTrace.WriteLine("本地数据库无水表信息，跳过采集");
                    Console.WriteLine("本地数据库无水表信息，跳过采集");
                    return;
                }

                var allMonitorData = new List<(string meterNo, string meterType, List<DT> data)>();
                int collectSuccess = 0;
                int collectFail = 0;

                // 每100个表一次批量请求（接口限制最多100块表）
                int batchSize = 100;
                int totalBatches = (int)Math.Ceiling((double)dbMeterList.Count / batchSize);

                for (int bi = 0; bi < totalBatches; bi++)
                {
                    var batchMeters = dbMeterList.Skip(bi * batchSize).Take(batchSize).ToList();
                    var batchNos = batchMeters.Select(m => m.meterNo).ToList();

                    XTrace.WriteLine("批量采集第 {0}/{1} 批，表数: {2}", bi + 1, totalBatches, batchMeters.Count);

                    try
                    {
                        // 调用批量接口
                        Dictionary<string, List<DT>> batchResult = GetBatchMonitorData(token, batchNos);

                        // 处理批量结果
                        foreach (var meter in batchMeters)
                        {
                            if (batchResult.TryGetValue(meter.meterNo, out List<DT> data) && data != null && data.Count > 0)
                            {
                                allMonitorData.Add((meter.meterNo, meter.meterType, data));
                                collectSuccess++;
                            }
                            else
                            {
                                collectFail++;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        XTrace.WriteLine("批量采集第 {0}/{1} 批异常: {2}", bi + 1, totalBatches, ex.Message);
                        // 批量失败时，降级为逐表请求确保数据完整
                        XTrace.WriteLine("降级为逐表采集...");
                        foreach (var meter in batchMeters)
                        {
                            try
                            {
                                List<DT> monitorData = GetMeterMonitorData(token, meter.meterNo);
                                if (monitorData != null && monitorData.Count > 0)
                                {
                                    allMonitorData.Add((meter.meterNo, meter.meterType, monitorData));
                                    collectSuccess++;
                                }
                                else
                                {
                                    collectFail++;
                                }
                            }
                            catch (Exception dex)
                            {
                                XTrace.WriteLine("采集水表 {0} 监控数据失败: {1}", meter.meterNo, dex.Message);
                                collectFail++;
                            }
                        }
                    }
                }

                XTrace.WriteLine("采集完成: 成功 {0} 个, 失败 {1} 个", collectSuccess, collectFail);
                Console.WriteLine("采集完成: 成功 {0} 个, 失败 {1} 个", collectSuccess, collectFail);

                // =============================================
                // 阶段4: 提取数据 + 组装数据
                // =============================================
                XTrace.WriteLine("--- 阶段4: 提取并组装上传数据 ---");
                Console.WriteLine("--- 阶段4: 提取并组装上传数据 ---");

                var uploadItems = new List<MeterDataItem>();
                int processSuccess = 0;
                int processFail = 0;

                foreach (var item in allMonitorData)
                {
                    try
                    {
                        List<MeterDataItem> items = ProcessDataOnly(item.meterNo, item.meterType, item.data);
                        if (items != null && items.Count > 0)
                        {
                            uploadItems.AddRange(items);
                            processSuccess++;
                        }
                        else
                        {
                            processFail++;
                        }
                    }
                    catch (Exception ex)
                    {
                        XTrace.WriteLine("处理水表 {0} 数据失败: {1}", item.meterNo, ex.Message);
                        processFail++;
                    }
                }

                XTrace.WriteLine("处理完成: 成功 {0} 个, 失败 {1} 个", processSuccess, processFail);
                Console.WriteLine("处理完成: 成功 {0} 个, 失败 {1} 个", processSuccess, processFail);

                // =============================================
                // 阶段5: 批量上传数据（RabbitMQ 队列推送，单消息体不超过1000个）
                // =============================================
                XTrace.WriteLine("--- 阶段5: 批量上传数据(RabbitMQ) ---");
                Console.WriteLine("--- 阶段5: 批量上传数据(RabbitMQ) ---");

                int uploadSuccess = 0;
                int uploadFail = 0;

                if (uploadItems.Count > 0)
                {
                    // 单个消息体不得超过1000个数据项
                    int upBatchSize = 1000;
                    int upTotalBatches = (int)Math.Ceiling((double)uploadItems.Count / upBatchSize);

                    for (int i = 0; i < upTotalBatches; i++)
                    {
                        var batch = uploadItems.Skip(i * upBatchSize).Take(upBatchSize).ToList();
                        try
                        {
                            UploadBatchData(batch);
                            uploadSuccess += batch.Count;

                            // 从批次中提取水表号，标记为已上传
                            var meterNos = batch.Select(b => ExtractMeterNoFromCode(b.code)).Distinct().ToList();
                            MeterDataStore.MarkAsUploaded(meterNos);

                            XTrace.WriteLine("推送第 {0}/{1} 批成功，本批 {2} 条", i + 1, upTotalBatches, batch.Count);
                        }
                        catch (Exception ex)
                        {
                            uploadFail += batch.Count;
                            XTrace.WriteLine("推送第 {0}/{1} 批失败: {2}", i + 1, upTotalBatches, ex.Message);
                        }
                    }
                }

                XTrace.WriteLine("上传完成: 成功 {0} 条, 失败 {1} 条", uploadSuccess, uploadFail);
                Console.WriteLine("上传完成: 成功 {0} 条, 失败 {1} 条", uploadSuccess, uploadFail);

                // =============================================
                // 阶段6: 更新配置
                // =============================================
                cfg.dateStart = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                cfg.Save();

                DateTime endTime = DateTime.Now;
                XTrace.WriteLine("{0}: ========== 采集完成 ==========", endTime.ToString("yyyy-MM-dd HH:mm:ss"));
                XTrace.WriteLine("采集成功: {0}, 采集失败: {1}, 处理成功: {2}, 处理失败: {3}, 上传成功: {4}, 上传失败: {5}, 总水表: {6}, 耗时: {7}秒",
                    collectSuccess, collectFail, processSuccess, processFail, uploadSuccess, uploadFail, meterList.Count, (endTime - startTime).TotalSeconds);
                Console.WriteLine("{0}: ========== 采集完成 ==========", endTime.ToString("yyyy-MM-dd HH:mm:ss"));
                Console.WriteLine("采集成功: {0}, 采集失败: {1}, 处理成功: {2}, 处理失败: {3}, 上传成功: {4}, 上传失败: {5}, 总水表: {6}, 耗时: {7}秒",
                    collectSuccess, collectFail, processSuccess, processFail, uploadSuccess, uploadFail, meterList.Count, (endTime - startTime).TotalSeconds);
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex?.GetTrue());
                Console.WriteLine("采集失败: {0}", ex.Message);
            }
            finally
            {
                isRuning = false;
                _lastExecutionTime = DateTime.Now;
            }
        }

        /// <summary>
        /// 获取认证Token
        /// </summary>
        private string GetAuthToken()
        {
            try
            {
                var appId = "";
                var appSecret = "";

                // 使用秒级 Unix 时间戳，避免与服务端验签时使用的单位不匹配导致“时间戳验证错误”
                var timeStamp = ConvertDateTimeToUnixTimestampSeconds(DateTime.UtcNow).ToString();

                // 生成签名：appId + appSecret + timeStamp
                var sign = EncryptMD5(appId + appSecret + timeStamp);

                var client = new RestClient("http://esmart-share.eslink.cc/v1/login/getToken");
                client.Timeout = -1;
                var request = new RestRequest(Method.POST);
                request.AddHeader("Content-Type", "application/json;charset=utf-8");
                request.AddHeader("appId", appId);
                request.AddHeader("sign", sign);
                request.AddHeader("timeStamp", timeStamp);

                IRestResponse response = client.Execute(request);

                var jsonString = response.Content;
                Console.WriteLine($"原始 JSON (GetAuthToken): {jsonString}");
                XTrace.WriteLine("原始 JSON (GetAuthToken): {0}", jsonString);

                if (response.StatusCode != HttpStatusCode.OK)
                {
                    XTrace.WriteLine("获取Token失败: {0}", response.StatusDescription);
                    return null;
                }

                var jsonObj = Newtonsoft.Json.Linq.JObject.Parse(response.Content);
                string token = jsonObj["result"]?["token"]?.ToString();

                if (string.IsNullOrEmpty(token))
                {
                    XTrace.WriteLine("Token解析失败: {0}", response.Content);
                    return null;
                }

                XTrace.WriteLine("Token获取成功");
                return token;
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
                return null;
            }
        }

        /// <summary>
        /// 获取所有水表信息（支持分页）
        /// </summary>
        private List<BasicInfo> GetAllMeters(string token)
        {
            List<BasicInfo> allMeters = new List<BasicInfo>();

            try
            {
                // 第一次请求获取总数
                var firstRequest = new Entryts
                {
                    pageNum = 1,
                    meterNo = "",
                    pageSize = 1000
                };

                var result = GetMeterPage(token, firstRequest);
                if (result == null)
                    return allMeters;

                int total = result.Total;
                allMeters.AddRange(result.Rows);

                XTrace.WriteLine("水表总数: {0}, 已获取: {1}", total, allMeters.Count);

                // 如果总数大于1000，分页获取
                if (total > 1000)
                {
                    int totalPages = (int)Math.Ceiling((double)total / 1000);

                    for (int page = 2; page <= totalPages; page++)
                    {
                        var pageRequest = new Entryts
                        {
                            pageNum = page,
                            meterNo = "",
                            pageSize = 1000
                        };

                        var pageResult = GetMeterPage(token, pageRequest);
                        if (pageResult != null && pageResult.Rows != null && pageResult.Rows.Count > 0)
                        {
                            allMeters.AddRange(pageResult.Rows);
                            XTrace.WriteLine("已获取第 {0}/{1} 页，当前总数: {2}", page, totalPages, allMeters.Count);
                        }
                    }
                }

                return allMeters;
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
                return allMeters;
            }
        }

        /// <summary>
        /// 获取单页水表数据
        /// </summary>
        private MeterPageResult GetMeterPage(string token, Entryts request)
        {
            try
            {
                var client = new RestClient("http://esmart-share.eslink.cc/v1/meter/queryMeterInfo");
                client.Timeout = -1;
                var restRequest = new RestRequest(Method.POST);
                restRequest.AddHeader("Content-Type", "application/json;charset=utf-8");
                restRequest.AddHeader("token", token);

                var body = JsonConvert.SerializeObject(request);
                restRequest.AddParameter("application/json;charset=utf-8", body, ParameterType.RequestBody);

                IRestResponse response = client.Execute(restRequest);

                var jsonString = response.Content;
                Console.WriteLine($"原始 JSON (GetMeterPage): {jsonString}");
                XTrace.WriteLine("原始 JSON (GetMeterPage): {0}", jsonString);

                if (response.StatusCode != HttpStatusCode.OK)
                {
                    XTrace.WriteLine("获取水表数据失败: {0}", response.StatusDescription);
                    return null;
                }

                var jsonObj = Newtonsoft.Json.Linq.JObject.Parse(response.Content);
                int total = jsonObj["result"]?["total"]?.ToObject<int>() ?? 0;
                string rowsJson = jsonObj["result"]?["rows"]?.ToString() ?? "[]";

                List<BasicInfo> rows = JsonConvert.DeserializeObject<List<BasicInfo>>(rowsJson) ?? new List<BasicInfo>();

                return new MeterPageResult
                {
                    Total = total,
                    Rows = rows
                };
            }
            catch (Exception ex)
            {
                XTrace.WriteException(ex);
                return null;
            }
        }

        /// <summary>
        /// 获取单个水表的监控数据
        /// </summary>
        private List<DT> GetMeterMonitorData(string token, string meterNo)
        {
            try
            {
                var client = new RestClient("http://esmart-share.eslink.cc/v1/meter/queryLastMonitorData");
                client.Timeout = -1;
                var request = new RestRequest(Method.POST);
                request.AddHeader("Content-Type", "application/json;charset=utf-8");
                request.AddHeader("token", token);

                var body = $@"{{ ""meterNo"":""{meterNo}"" }}";
                request.AddParameter("application/json;charset=utf-8", body, ParameterType.RequestBody);

                IRestResponse response = client.Execute(request);

                var jsonString = response.Content;
                Console.WriteLine($"原始 JSON (GetMeterMonitorData): {jsonString}");
                XTrace.WriteLine("原始 JSON (GetMeterMonitorData): {0}", jsonString);

                if (response.StatusCode != HttpStatusCode.OK)
                {
                    XTrace.WriteLine("获取水表 {0} 监控数据失败: {1}", meterNo, response.StatusDescription);
                    return null;
                }

                var jsonObj = Newtonsoft.Json.Linq.JObject.Parse(response.Content);
                string resultJson = jsonObj["result"]?.ToString() ?? "[]";

                List<DT> monitorData = JsonConvert.DeserializeObject<List<DT>>(resultJson) ?? new List<DT>();

                return monitorData;
            }
            catch (Exception ex)
            {
                XTrace.WriteLine("获取水表 {0} 监控数据异常: {1}", meterNo, ex.Message);
                return null;
            }
        }

        /// <summary>
        /// 批量获取多个水表的监控数据（最新数据），最多100块表
        /// URI: /v1/meter/queryLastMonitorDataMeterNos
        /// 返回 Dictionary: key=meterNo, value=该水表的采集数据列表
        /// </summary>
        private Dictionary<string, List<DT>> GetBatchMonitorData(string token, List<string> meterNos)
        {
            if (meterNos == null || meterNos.Count == 0)
                return new Dictionary<string, List<DT>>();

            if (meterNos.Count > 100)
            {
                XTrace.WriteLine("批量接口单次请求不得超过100块表，当前: {0}", meterNos.Count);
                meterNos = meterNos.Take(100).ToList();
            }

            var result = new Dictionary<string, List<DT>>();

            try
            {
                var client = new RestClient("http://esmart-share.eslink.cc/v1/meter/queryLastMonitorDataMeterNos");
                client.Timeout = -1;
                var request = new RestRequest(Method.POST);
                request.AddHeader("Content-Type", "application/json;charset=utf-8");
                request.AddHeader("token", token);

                string body = JsonConvert.SerializeObject(new { meterNos = meterNos });
                request.AddParameter("application/json;charset=utf-8", body, ParameterType.RequestBody);

                IRestResponse response = client.Execute(request);

                var jsonString = response.Content;
                XTrace.WriteLine("批量获取监控数据，请求表数: {0}，返回: {1}", meterNos.Count, jsonString);

                if (response.StatusCode != HttpStatusCode.OK)
                {
                    XTrace.WriteLine("批量获取监控数据失败: {0}", response.StatusDescription);
                    return result;
                }

                var jsonObj = Newtonsoft.Json.Linq.JObject.Parse(response.Content);
                string resultJson = jsonObj["result"]?.ToString() ?? "[]";

                List<DT> monitorData = JsonConvert.DeserializeObject<List<DT>>(resultJson) ?? new List<DT>();

                // 按 meterNo 分组
                foreach (var item in monitorData)
                {
                    if (string.IsNullOrEmpty(item.meterNo))
                        continue;

                    if (!result.ContainsKey(item.meterNo))
                        result[item.meterNo] = new List<DT>();

                    result[item.meterNo].Add(item);
                }

                XTrace.WriteLine("批量获取成功，表数: {0}/{1}", result.Count, meterNos.Count);
            }
            catch (Exception ex)
            {
                XTrace.WriteLine("批量获取监控数据异常: {0}", ex.Message);
            }

            return result;
        }

        /// <summary>
        /// 仅处理数据（提取字段、校验过期、按厂家格式v3组装），不上传。
        /// 根据 meterType 区分小表（机械无阀）和大表（远传大表）。
        /// </summary>
        private List<MeterDataItem> ProcessDataOnly(string meterNo, string meterType, List<DT> monitorData)
        {
            string acquisitionTime = "";
            string FlowForward = "";
            string FlowReverse = "";

            // 提取正/负累积流量及采集时间
            foreach (var item in monitorData)
            {
                if (item.dataType == "正累积流量")
                {
                    meterNo = item.meterNo;
                    acquisitionTime = item.acquisitionTime;
                    FlowForward = item.monitorData;
                }
                else if (item.dataType == "负累积流量")
                {
                    FlowReverse = item.monitorData;
                }
            }

            // 检查数据是否过期（超过7天不处理）
            if (string.IsNullOrEmpty(acquisitionTime))
            {
                XTrace.WriteLine("水表 {0} 无采集时间数据，跳过处理", meterNo);
                return null;
            }

            DateTime acqDate = acquisitionTime.ToDateTime();
            TimeSpan ts = DateTime.Now - acqDate;
            if (ts.Days >= 7)
            {
                XTrace.WriteLine("水表 {0} 数据已过期（{1}天前），跳过处理", meterNo, ts.Days);
                return null;
            }

            // 采集时间转 unix 时间戳毫秒
            long timestampMs = ConvertDateTimeToUnixTimestamp(acqDate);

            // 解析流量数值
            double ff = double.TryParse(FlowForward, out double f) ? f : 0;
            double fr = double.TryParse(FlowReverse, out double r) ? r : 0;
            double diff = ff - fr;

            var items = new List<MeterDataItem>();

            // 根据 meterType 区分小表/大表
            if (!string.IsNullOrEmpty(meterType) && meterType.Contains("机械无阀"))
            {
                // 小表：只推 SBDS（实际累计）
                items.Add(new MeterDataItem
                {
                    s = "SBDS",
                    v = diff,
                    t = timestampMs,
                    code = $"sh3h_{meterNo}_SBDS"
                });
            }
            else if (!string.IsNullOrEmpty(meterType) && meterType.Contains("远传大表"))
            {
                // 大表：推 ZXLJ（正向累计）、FXLJ（负向累计）、SJLJ（实际累计）
                items.Add(new MeterDataItem
                {
                    s = "ZXLJ",
                    v = ff,
                    t = timestampMs,
                    code = $"sh3h_{meterNo}_ZXLJ"
                });
                items.Add(new MeterDataItem
                {
                    s = "FXLJ",
                    v = fr,
                    t = timestampMs,
                    code = $"sh3h_{meterNo}_FXLJ"
                });
                items.Add(new MeterDataItem
                {
                    s = "SJLJ",
                    v = diff,
                    t = timestampMs,
                    code = $"sh3h_{meterNo}_SJLJ"
                });
            }
            else
            {
                // 未知表类型，默认按大表处理
                XTrace.WriteLine("水表 {0} 未知表类型({1})，默认按大表处理", meterNo, meterType);
                items.Add(new MeterDataItem
                {
                    s = "ZXLJ",
                    v = ff,
                    t = timestampMs,
                    code = $"sh3h_{meterNo}_ZXLJ"
                });
                items.Add(new MeterDataItem
                {
                    s = "FXLJ",
                    v = fr,
                    t = timestampMs,
                    code = $"sh3h_{meterNo}_FXLJ"
                });
                items.Add(new MeterDataItem
                {
                    s = "SJLJ",
                    v = diff,
                    t = timestampMs,
                    code = $"sh3h_{meterNo}_SJLJ"
                });
            }

            return items;
        }

        /// <summary>
        /// 批量推送数据到 RabbitMQ 队列（单消息体不得超过1000个数据项）
        /// </summary>
        private void UploadBatchData(List<MeterDataItem> items)
        {
            if (items == null || items.Count == 0)
                return;

            var cfg = APIISetting.Current;

            // 序列化为 JSON
            string jsonData = JsonConvert.SerializeObject(items);
            byte[] body = Encoding.UTF8.GetBytes(jsonData);

            // 创建 RabbitMQ 连接
            var factory = new ConnectionFactory
            {
                HostName = cfg.mqHost,
                Port = cfg.mqPort,
                UserName = cfg.mqUserName,
                Password = cfg.mqPassword,
                VirtualHost = cfg.mqVirtualHost
            };

            using (var connection = factory.CreateConnection())
            using (var channel = connection.CreateModel())
            {
                // 声明队列（幂等操作，队列不存在时创建）
                channel.QueueDeclare(
                    queue: cfg.mqQueueName,
                    durable: true,
                    exclusive: false,
                    autoDelete: false,
                    arguments: null);

                // 设置消息持久化
                var properties = channel.CreateBasicProperties();
                properties.Persistent = true;
                properties.ContentType = "application/json";

                // 发布消息
                channel.BasicPublish(
                    exchange: "",
                    routingKey: cfg.mqQueueName,
                    basicProperties: properties,
                    body: body);

                XTrace.WriteLine("RabbitMQ 推送成功，队列: {0}, 数据量: {1}", cfg.mqQueueName, items.Count);
            }
        }

        /// <summary>
        /// 处理并上传数据（保留原方法作为兼容，内部调用拆分后的方法）
        /// </summary>
        private void ProcessAndUploadData(string meterNo, string meterType, List<DT> monitorData)
        {
            try
            {
                List<MeterDataItem> items = ProcessDataOnly(meterNo, meterType, monitorData);
                if (items != null && items.Count > 0)
                {
                    UploadBatchData(items);
                }
            }
            catch (Exception ex)
            {
                XTrace.WriteLine("处理水表 {0} 数据异常: {1}", meterNo, ex.Message);
                throw;
            }
        }

        /// <summary>
        /// 从符合编码中提取水表号
        /// code 格式: sh3h_{meterNo}_{监测量编码}
        /// </summary>
        private static string ExtractMeterNoFromCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            int first = code.IndexOf('_');
            int last = code.LastIndexOf('_');
            if (first >= 0 && last > first)
                return code.Substring(first + 1, last - first - 1);
            return "";
        }

        /// <summary>
        /// 将DateTime转换为Unix时间戳（毫秒）- 兼容旧版本.NET Framework
        /// </summary>
        private long ConvertDateTimeToUnixTimestamp(DateTime dateTime)
        {
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            TimeSpan diff = dateTime.ToUniversalTime() - epoch;
            return (long)diff.TotalMilliseconds;
        }

        /// <summary>
        /// 将DateTime转换为Unix时间戳（秒）- 兼容旧版本.NET Framework
        /// </summary>
        private long ConvertDateTimeToUnixTimestampSeconds(DateTime dateTime)
        {
            DateTime epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            TimeSpan diff = dateTime.ToUniversalTime() - epoch;
            return (long)diff.TotalSeconds;
        }
        /// <summary>
        /// MD5加密字符串
        /// </summary>
        /// <param name="input">待加密的字符串</param>
        /// <returns>MD5加密后的32位小写字符串</returns>
        private string EncryptMD5(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(input);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                // 转换为32位小写十六进制字符串
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                {
                    sb.Append(hashBytes[i].ToString("x2"));
                }
                return sb.ToString();
            }
        }
    }
}