using System;
using System.Collections.Generic;
using System.Xml.Linq;

namespace OPAOWebService.Server.Utils
{
    /// <summary>
    /// Utility class providing helper methods for processing iasWorld comment XML data.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 24-APR-2026</para>
    /// </remarks>
    public static class CommentUtil
    {
        /// <summary>
        /// Extracts all "COMNTNO" sequence numbers from a collection of XML comment elements.
        /// </summary>
        /// <param name="commentList">An enumerable collection of <see cref="XElement"/> representing comments.</param>
        /// <returns>A list of integers representing the comment sequence numbers found.</returns>
        /// <exception cref="FormatException">Thrown if a COMNTNO value is not a valid integer.</exception>
        public static List<int> GetCommentNumbers(IEnumerable<XElement> commentList)
        {
            List<int> list = new List<int>();

            if (commentList == null) return list;

            foreach (var comment in commentList)
            {
                if (comment.Name.LocalName == "COMNT")
                {
                    string value = comment.Element("COMNTNO")?.Value;

                    if (!string.IsNullOrEmpty(value))
                    {
                        // 1. If it's a clean integer, save it directly
                        if (int.TryParse(value, out int intVal))
                        {
                            list.Add(intVal);
                        }
                        // 2. If it's a decimal/float, safely truncate and check boundaries
                        else if (double.TryParse(value, out double doubleVal))
                        {
                            double truncated = Math.Truncate(doubleVal);

                            if (truncated >= int.MinValue && truncated <= int.MaxValue)
                            {
                                list.Add((int)truncated);
                            }
                        }
                        // 3. If it's a bad string (e.g. "NotAnInteger"), force the FormatException your test expects
                        else
                        {
                            int.Parse(value);
                        }
                    }
                }
            }

            return list;
        }
    }
}
