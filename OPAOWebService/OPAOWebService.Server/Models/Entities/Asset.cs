using OPAOWebService.Server.Models.Entities.Interfaces;
using System;
using System.Xml.Linq;

namespace OPAOWebService.Server.Models.Entities
{
    /// <summary>
    /// Represents the Personal Property Asset (ASSET) entity used for iasWorld XML payloads.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> Asset.cs</para>
    /// </remarks>
    public class Asset : IXElement
    {
        /// <summary> Gets or sets the parcel identifier. </summary>
        public string Parid { get; set; } = string.Empty;

        /// <summary> Gets or sets the tax year. </summary>
        public int TaxYr { get; set; }

        /// <summary> Gets or sets the filing year. </summary>
        public int FileYr { get; set; }

        /// <summary> Gets or sets the asset identifier. </summary>
        public int AssetId { get; set; }

        /// <summary> Gets or sets the personal property category. </summary>
        public string Category { get; set; } = string.Empty;

        /// <summary> Gets or sets the personal property class. </summary>
        public string PpClass { get; set; } = string.Empty;

        /// <summary> Gets or sets the personal property type. </summary>
        public string PpType { get; set; } = string.Empty;

        /// <summary> Gets or sets the tax district code. </summary>
        public string TaxDist { get; set; } = string.Empty;

        /// <summary> Gets or sets the sequence number. </summary>
        public int Seq { get; set; }

        /// <summary> Gets or sets the current record flag (e.g., "Y"). </summary>
        public string Cur { get; set; } = string.Empty;

        /// <summary> Gets or sets the user who last updated the record. </summary>
        public string Who { get; set; } = string.Empty;

        /// <summary> Gets or sets the user or process that last calculated the record. </summary>
        public string WhoCalc { get; set; } = string.Empty;

        /// <summary> Gets or sets the line number. </summary>
        public int LineNo { get; set; }

        /// <summary> Gets or sets the asset description. </summary>
        public string Descr { get; set; } = string.Empty;

        /// <summary> Gets or sets the personal property calculation method. </summary>
        public string PpCalc { get; set; } = string.Empty;

        /// <summary> Gets or sets the number of units. </summary>
        public decimal NoUnits { get; set; }

        /// <summary> Gets or sets the year acquired. </summary>
        public int YrAcqd { get; set; }

        /// <summary> Gets or sets the asset age. </summary>
        public int Age { get; set; }

        /// <summary> Gets or sets the taxpayer reported value. </summary>
        public decimal TxpyVal { get; set; }

        /// <summary> Gets or sets the original cost. </summary>
        public decimal OrigCost { get; set; }

        /// <summary> Gets or sets the replacement cost new (RCN). </summary>
        public decimal Rcn { get; set; }

        /// <summary> Gets or sets the depreciation schedule code. </summary>
        public string Sched { get; set; } = string.Empty;

        /// <summary> Gets or sets the percent good. </summary>
        public decimal PctGood { get; set; }

        /// <summary> Gets or sets the trend factor. </summary>
        public decimal Trend { get; set; }

        /// <summary> Gets or sets the depreciated cost. </summary>
        public decimal DeprCost { get; set; }

        /// <summary> Gets or sets the appraised value. </summary>
        public decimal AprVal { get; set; }

        /// <summary> Gets or sets the calculation flag. </summary>
        public string CalcFlag { get; set; } = string.Empty;

        /// <summary> Gets or sets the post flag. </summary>
        public string PostFlag { get; set; } = string.Empty;

        /// <summary> Gets or sets the internal iasWorld unique identifier for the asset. </summary>
        public long IaswId { get; set; }

        /// <summary> Gets or sets the transaction identifier. </summary>
        public long TransId { get; set; }

        /// <summary> Gets or sets the initial value. </summary>
        public decimal InitVal { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="Asset"/> class with default values.
        /// </summary>
        public Asset() { }

        /// <summary>
        /// Initializes a new instance of the <see cref="Asset"/> class with a parcel identifier and tax year.
        /// </summary>
        /// <param name="parcelId">The parcel identifier.</param>
        /// <param name="taxYear">The assessment tax year.</param>
        public Asset(string parcelId, int taxYear)
        {
            this.Parid = parcelId ?? string.Empty;
            this.TaxYr = taxYear;
        }

        /// <summary>
        /// Serializes the <see cref="Asset"/> instance into an iasWorld-compatible <see cref="XElement"/> payload.
        /// </summary>
        /// <returns>An <see cref="XElement"/> representing the <c>IASW_V_PPDETASSETS</c> XML structure.</returns>
        public XElement ToXElement()
        {
            XElement assetElement = new XElement("IASW_V_PPDETASSET", new XAttribute("id", 1));
            DateTime currentDateTime = DateTime.Now;
            string formattedDate = currentDateTime.ToString("dd-MMM-yyyy").ToUpper();
            string sysDate = currentDateTime.ToString("dd-MMM-yy").ToUpper();

            AddIfNotEmpty(assetElement, "JUR", "9");
            AddIfNotEmpty(assetElement, "PARID", Parid);
            AddIfNotEmpty(assetElement, "TAXYR", TaxYr);
            //AddIfNotEmpty(assetElement, "FILEYR", FileYr);
            //AddIfNotEmpty(assetElement, "ASSETID", AssetId);
            //AddIfNotEmpty(assetElement, "CATEGORY", Category);
            //AddIfNotEmpty(assetElement, "PPCLASS", PpClass);
            //AddIfNotEmpty(assetElement, "PPTYPE", PpType);
            //AddIfNotEmpty(assetElement, "TAXDIST", TaxDist);
            //AddIfNotEmpty(assetElement, "SEQ", Seq);
            //AddIfNotEmpty(assetElement, "CUR", "Y");
            //AddIfNotEmpty(assetElement, "WHO", Who);
            //AddIfNotEmpty(assetElement, "WEN", formattedDate);
            //AddIfNotEmpty(assetElement, "WHOCALC", WhoCalc);
            //AddIfNotEmpty(assetElement, "WENCALC", formattedDate);
            //AddIfNotEmpty(assetElement, "LINENO", LineNo);
            //AddIfNotEmpty(assetElement, "DESCR", Descr);
            //AddIfNotEmpty(assetElement, "PPCALC", PpCalc);
            //AddIfNotEmpty(assetElement, "NOUNITS", NoUnits);
            //AddIfNotEmpty(assetElement, "YRACQD", YrAcqd);
            //AddIfNotEmpty(assetElement, "AGE", Age);
            //AddIfNotEmpty(assetElement, "TXPYVAL", TxpyVal);
            //AddIfNotEmpty(assetElement, "ORIGCOST", OrigCost);
            //AddIfNotEmpty(assetElement, "RCN", Rcn);
            //AddIfNotEmpty(assetElement, "SCHED", null);
            //AddIfNotEmpty(assetElement, "PCTGOOD", PctGood);
            //AddIfNotEmpty(assetElement, "TREND", Trend);
            //AddIfNotEmpty(assetElement, "DEPRCOST", DeprCost);
            //AddIfNotEmpty(assetElement, "APRVAL", AprVal);
            //AddIfNotEmpty(assetElement, "CALCFLAG", CalcFlag);
            //AddIfNotEmpty(assetElement, "POSTFLAG", PostFlag);
            AddIfNotEmpty(assetElement, "IASW_ID", "179216430");
            assetElement.Add(new XElement("DEACTIVAT", string.Empty));
            //AddIfNotEmpty(assetElement, "TRANS_ID", TransId);
            //AddIfNotEmpty(assetElement, "INITVAL", InitVal);

            return new XElement("IASW_V_PPDETASSETS", assetElement);
        }

        /// <summary>
        /// Adds a child XML element to the parent node if the provided value is not null or whitespace.
        /// </summary>
        /// <param name="parent">The parent <see cref="XElement"/> to append to.</param>
        /// <param name="tagName">The XML element tag name.</param>
        /// <param name="value">The value to serialize into the element.</param>
        private static void AddIfNotEmpty(XElement parent, string tagName, object? value)
        {
            if (value == null) return;

            string? text = value.ToString();
            if (!string.IsNullOrWhiteSpace(text))
            {
                parent.Add(new XElement(tagName, text));
            }
        }
    }
}
