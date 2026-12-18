using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace OPAOWebService.Utils
{
    /// <summary>
    /// Utility class providing helper methods for processing iasWorld comment XML data.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> CommentUtil.cs</para>
    /// </remarks>
    public static class CommentUtil
    {
        /// <summary>
        /// Extracts all "COMNTNO" sequence numbers from a collection of XML comment elements.
        /// </summary>
        /// <param name="comntList">An enumerable collection of <see cref="XElement"/> representing comments.</param>
        /// <returns>A list of integers representing the comment sequence numbers found.</returns>
        /// <exception cref="FormatException">Thrown if a COMNTNO value is not a valid integer format.</exception>
        public static List<int> GetCommentNumbers(IEnumerable<XElement>? comntList)
        {
            List<int> list = new List<int>();

            if (comntList == null) return list;

            foreach (var comment in comntList)
            {
                if (comment != null && comment.Name.LocalName == "COMNT")
                {
                    // Safe trim handling to remove accidental legacy whitespace padding
                    string? value = comment.Element("COMNTNO")?.Value?.Trim();

                    if (!string.IsNullOrEmpty(value))
                    {
                        // 1. Try a straightforward clean integer conversion
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intVal))
                        {
                            list.Add(intVal);
                        }
                        // 2. Fall back to an explicit Float style parse to capture legacy exponents (e.g., 1.0E+2) and decimals
                        else if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double doubleVal))
                        {
                            double truncated = Math.Truncate(doubleVal);

                            if (truncated >= int.MinValue && truncated <= int.MaxValue)
                            {
                                list.Add((int)truncated);
                            }
                        }
                        // 3. Keep the unit test compatibility active by throwing FormatException for genuine bad text strings
                        else
                        {
                            throw new FormatException($"Input string '{value}' was not in a correct format for an ID.");
                        }
                    }
                }
            }

            return list;
        }
    }
}
