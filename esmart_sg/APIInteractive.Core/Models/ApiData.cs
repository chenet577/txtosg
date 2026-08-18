using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace APIInteractive.Core.Models
{

    /// <summary>
    /// 返回
    /// </summary>
    public class DBResult
    {
        /// <summary>总行数</summary>
        public int Total { set; get; }
        /// <summary>本帧行数</summary>
        public int Current { set; get; }
        /// <summary>开始行，0表示第一行</summary>
        public int startRowIndex { set; get; }
        /// <summary>返回行数，0表示起始之后剩余所有行</summary>
        public int mumRows { set; get; }
        /// <summary>数据内容</summary>
        public object Content { set; get; }
    }

 

    /// <summary>
    /// 设备信息
    /// </summary>

    public class BasicInfo
    {
        #region 属性
        /// <summary>地址</summary>
        public String address { get; set; }

        /// <summary>平台表唯一ID</summary>
        public String meterId { get; set; }

        /// <summary>表号</summary>
        public String meterNo { get; set; }

        /// <summary>表具类型</summary>
        public String meterType { get; set; }

        /// <summary>经纬度</summary>
        public String positionValue { get; set; }

        /// <summary>表具信息</summary>
        public String supplierInfo { get; set; }

        #endregion
    }
    public class UPData
    {
        /// <summary>���̱��</summary>
        public int ManufacturerID { set; get; }
        /// <summary>����ʱ��</summary>
        public String Date { get; set; }
        /// <summary>��֡����</summary>
        public int Current { set; get; }
        /// <summary>������</summary>
        public object Content { set; get; }
    }

    /// <summary>
    /// 厂家数据接收格式（v3）
    /// </summary>
    public class MeterDataItem
    {
        /// <summary>编码</summary>
        public string s { get; set; }

        /// <summary>采集值</summary>
        public double v { get; set; }

        /// <summary>采集时间（unix时间戳毫秒）</summary>
        public long t { get; set; }

        /// <summary>符合编码：协议名称_设备唯一识别码_监测量类型编码</summary>
        public string code { get; set; }
    }
}
