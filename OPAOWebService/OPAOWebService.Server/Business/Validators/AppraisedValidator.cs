using OPAOWebService.Server.Business.Validators.Interfaces;
using System;
using System.Collections.Generic;

namespace OPAOWebService.Server.Business.Validators
{
    /// <summary>
    /// Validates appraised values for land and buildings to ensure they meet business and mathematical rules.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> AppraisedValidator.cs</para>
    /// </remarks>
    public class AppraisedValidator : BaseValidator, IValidationError
    {
        private readonly int _revisedLand;
        private readonly int _revisedBldg;
        private readonly int _revisedTot;

        /// <inheritdoc />
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="AppraisedValidator"/> class with specific appraisal values.
        /// </summary>
        /// <param name="RevisedLand">The revised land value.</param>
        /// <param name="RevisedBldg">The revised building value.</param>
        /// <param name="RevisedTot">The total revised value.</param>
        public AppraisedValidator(int RevisedLand, int RevisedBldg, int RevisedTot)
        {
            this._revisedLand = RevisedLand;
            this._revisedBldg = RevisedBldg;
            this._revisedTot = RevisedTot;
        }

        /// <summary>
        /// Validates that all values are non-negative and that the sum of land and building equals the total.
        /// </summary>
        /// <returns>True if all appraisal rules are met; otherwise, false.</returns>
        public override bool IsValid()
        {
            // 1. Map labels to the actual int values
            var data = new Dictionary<string, int>
            {
                { "RevisedLand", this._revisedLand },
                { "RevisedBldg", this._revisedBldg },
                { "RevisedTot",  this._revisedTot }
            };

            // 2. Loop through and check: Is it positive?
            foreach (var entry in data)
            {
                // Since entry.Value is already an int, no TryParse is needed
                if (entry.Value < 0)
                {
                    this.ErrorMessage = $"Error: Invalid Input{Environment.NewLine}" +
                                        $"Description: {entry.Key} cannot be less than 0{Environment.NewLine}" +
                                        $"{entry.Key}: {entry.Value}";
                    return false;
                }
            }

            // 3. Math Check (Business Rule)
            if (this._revisedLand + this._revisedBldg != this._revisedTot)
            {
                this.ErrorMessage = $"Error: Computation Mismatch.{Environment.NewLine}" +
                                    $"Description: Land ({this._revisedLand}) + Building ({this._revisedBldg}) must equal Total ({this._revisedTot}).";
                return false;
            }

            this.ErrorMessage = string.Empty;
            return true;
        }
    }
}
