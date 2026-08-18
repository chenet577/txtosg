using System;
using System.Collections.Generic;
using System.ComponentModel;
using XCode;
using XCode.Configuration;
using XCode.DataAccessLayer;

namespace APIInteractive.Core
{
    /// <summary></summary>
    [Serializable]
    [DataObject]
    [BindIndex("PK__tianxin__3214EC273B75D760", true, "ID")]
    [BindTable("Tianxin", Description = "", ConnName = "APIInteractive", DbType = DatabaseType.SqlServer)]
    public partial class Tianxin : ITianxin
    {
        #region 属性
        private String _ID;
        /// <summary></summary>
        [DisplayName("ID")]
        [DataObjectField(true, false, false, 32)]
        [BindColumn("ID", "", "varchar(32)")]
        public String ID { get { return _ID; } set { if (OnPropertyChanging(__.ID, value)) { _ID = value; OnPropertyChanged(__.ID); } } }

        private String _EntryID;
        /// <summary></summary>
        [DisplayName("EntryID")]
        [DataObjectField(false, false, true, 32)]
        [BindColumn("EntryID", "", "varchar(32)")]
        public String EntryID { get { return _EntryID; } set { if (OnPropertyChanging(__.EntryID, value)) { _EntryID = value; OnPropertyChanged(__.EntryID); } } }

        private DateTime _UploadDate;
        /// <summary></summary>
        [DisplayName("UploadDate")]
        [DataObjectField(false, false, true, 0)]
        [BindColumn("UploadDate", "", "datetime")]
        public DateTime UploadDate { get { return _UploadDate; } set { if (OnPropertyChanging(__.UploadDate, value)) { _UploadDate = value; OnPropertyChanged(__.UploadDate); } } }

        private Double _Instantaneous;
        /// <summary></summary>
        [DisplayName("Instantaneous")]
        [DataObjectField(false, false, true, 0)]
        [BindColumn("Instantaneous", "", "float")]
        public Double Instantaneous { get { return _Instantaneous; } set { if (OnPropertyChanging(__.Instantaneous, value)) { _Instantaneous = value; OnPropertyChanged(__.Instantaneous); } } }

        private Double _PositiveFlow;
        /// <summary></summary>
        [DisplayName("PositiveFlow")]
        [DataObjectField(false, false, true, 0)]
        [BindColumn("PositiveFlow", "", "float")]
        public Double PositiveFlow { get { return _PositiveFlow; } set { if (OnPropertyChanging(__.PositiveFlow, value)) { _PositiveFlow = value; OnPropertyChanged(__.PositiveFlow); } } }

        private Double _ReverseFlow;
        /// <summary></summary>
        [DisplayName("ReverseFlow")]
        [DataObjectField(false, false, true, 0)]
        [BindColumn("ReverseFlow", "", "float")]
        public Double ReverseFlow { get { return _ReverseFlow; } set { if (OnPropertyChanging(__.ReverseFlow, value)) { _ReverseFlow = value; OnPropertyChanged(__.ReverseFlow); } } }

        private Double _Pressure1;
        /// <summary></summary>
        [DisplayName("Pressure1")]
        [DataObjectField(false, false, true, 0)]
        [BindColumn("Pressure1", "", "float")]
        public Double Pressure1 { get { return _Pressure1; } set { if (OnPropertyChanging(__.Pressure1, value)) { _Pressure1 = value; OnPropertyChanged(__.Pressure1); } } }

        private Double _Pressure2;
        /// <summary></summary>
        [DisplayName("Pressure2")]
        [DataObjectField(false, false, true, 0)]
        [BindColumn("Pressure2", "", "float")]
        public Double Pressure2 { get { return _Pressure2; } set { if (OnPropertyChanging(__.Pressure2, value)) { _Pressure2 = value; OnPropertyChanged(__.Pressure2); } } }

        private Double _Voltage;
        /// <summary></summary>
        [DisplayName("Voltage")]
        [DataObjectField(false, false, true, 0)]
        [BindColumn("Voltage", "", "float")]
        public Double Voltage { get { return _Voltage; } set { if (OnPropertyChanging(__.Voltage, value)) { _Voltage = value; OnPropertyChanged(__.Voltage); } } }

        private DateTime _Readtime;
        /// <summary></summary>
        [DisplayName("Readtime")]
        [DataObjectField(false, false, true, 0)]
        [BindColumn("Readtime", "", "datetime")]
        public DateTime Readtime { get { return _Readtime; } set { if (OnPropertyChanging(__.Readtime, value)) { _Readtime = value; OnPropertyChanged(__.Readtime); } } }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        public override Object this[String name]
        {
            get
            {
                switch (name)
                {
                    case __.ID : return _ID;
                    case __.EntryID : return _EntryID;
                    case __.UploadDate : return _UploadDate;
                    case __.Instantaneous : return _Instantaneous;
                    case __.PositiveFlow : return _PositiveFlow;
                    case __.ReverseFlow : return _ReverseFlow;
                    case __.Pressure1 : return _Pressure1;
                    case __.Pressure2 : return _Pressure2;
                    case __.Voltage : return _Voltage;
                    case __.Readtime : return _Readtime;
                    default: return base[name];
                }
            }
            set
            {
                switch (name)
                {
                    case __.ID : _ID = Convert.ToString(value); break;
                    case __.EntryID : _EntryID = Convert.ToString(value); break;
                    case __.UploadDate : _UploadDate = Convert.ToDateTime(value); break;
                    case __.Instantaneous : _Instantaneous = Convert.ToDouble(value); break;
                    case __.PositiveFlow : _PositiveFlow = Convert.ToDouble(value); break;
                    case __.ReverseFlow : _ReverseFlow = Convert.ToDouble(value); break;
                    case __.Pressure1 : _Pressure1 = Convert.ToDouble(value); break;
                    case __.Pressure2 : _Pressure2 = Convert.ToDouble(value); break;
                    case __.Voltage : _Voltage = Convert.ToDouble(value); break;
                    case __.Readtime : _Readtime = Convert.ToDateTime(value); break;
                    default: base[name] = value; break;
                }
            }
        }
        #endregion

        #region 字段名
        /// <summary>取得Tianxin字段信息的快捷方式</summary>
        public partial class _
        {
            /// <summary></summary>
            public static readonly Field ID = FindByName(__.ID);

            /// <summary></summary>
            public static readonly Field EntryID = FindByName(__.EntryID);

            /// <summary></summary>
            public static readonly Field UploadDate = FindByName(__.UploadDate);

            /// <summary></summary>
            public static readonly Field Instantaneous = FindByName(__.Instantaneous);

            /// <summary></summary>
            public static readonly Field PositiveFlow = FindByName(__.PositiveFlow);

            /// <summary></summary>
            public static readonly Field ReverseFlow = FindByName(__.ReverseFlow);

            /// <summary></summary>
            public static readonly Field Pressure1 = FindByName(__.Pressure1);

            /// <summary></summary>
            public static readonly Field Pressure2 = FindByName(__.Pressure2);

            /// <summary></summary>
            public static readonly Field Voltage = FindByName(__.Voltage);

            /// <summary></summary>
            public static readonly Field Readtime = FindByName(__.Readtime);

            static Field FindByName(String name) { return Meta.Table.FindByName(name); }
        }

        /// <summary>取得Tianxin字段名称的快捷方式</summary>
        public partial class __
        {
            /// <summary></summary>
            public const String ID = "ID";

            /// <summary></summary>
            public const String EntryID = "EntryID";

            /// <summary></summary>
            public const String UploadDate = "UploadDate";

            /// <summary></summary>
            public const String Instantaneous = "Instantaneous";

            /// <summary></summary>
            public const String PositiveFlow = "PositiveFlow";

            /// <summary></summary>
            public const String ReverseFlow = "ReverseFlow";

            /// <summary></summary>
            public const String Pressure1 = "Pressure1";

            /// <summary></summary>
            public const String Pressure2 = "Pressure2";

            /// <summary></summary>
            public const String Voltage = "Voltage";

            /// <summary></summary>
            public const String Readtime = "Readtime";
        }
        #endregion
    }

    /// <summary>接口</summary>
    public partial interface ITianxin
    {
        #region 属性
        /// <summary></summary>
        String ID { get; set; }

        /// <summary></summary>
        String EntryID { get; set; }

        /// <summary></summary>
        DateTime UploadDate { get; set; }

        /// <summary></summary>
        Double Instantaneous { get; set; }

        /// <summary></summary>
        Double PositiveFlow { get; set; }

        /// <summary></summary>
        Double ReverseFlow { get; set; }

        /// <summary></summary>
        Double Pressure1 { get; set; }

        /// <summary></summary>
        Double Pressure2 { get; set; }

        /// <summary></summary>
        Double Voltage { get; set; }

        /// <summary></summary>
        DateTime Readtime { get; set; }
        #endregion

        #region 获取/设置 字段值
        /// <summary>获取/设置 字段值</summary>
        /// <param name="name">字段名</param>
        /// <returns></returns>
        Object this[String name] { get; set; }
        #endregion
    }
}