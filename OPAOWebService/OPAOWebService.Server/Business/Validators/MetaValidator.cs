using OPAOWebService.Server.Business.Validators.Interfaces;
using System;

namespace OPAOWebService.Server.Business.Validators
{
    /// <summary>
    /// Validates metadata fields for property transactions to ensure required strings are present and non-empty.
    /// </summary>
    /// <remarks>
    /// <para><strong>Author:</strong> Joseph Adogeri</para>
    /// <para><strong>Since:</strong> 17-DEC-2026</para>
    /// <para><strong>Version:</strong> 2.0.0</para>
    /// <para><strong>File:</strong> MetaValidator.cs</para>
    /// </remarks>
    public class MetaValidator : BaseValidator, IValidationError
    {
        private readonly string? _parcelId;
        private readonly string? _reasonCode;
        private readonly string? _notes;
        private readonly string? _manualCode;

        /// <inheritdoc />
        public string ErrorMessage { get; set; } = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="MetaValidator"/> class with parcel metadata.
        /// </summary>
        /// <param name="ParcelId">The unique identifier for the parcel.</param>
        /// <param name="ReasonCode">The reason code for the transaction.</param>
        /// <param name="Notes">Primary comment or note text.</param>
        /// <param name="ManualCode">Status or categorization flag of manual codes.</param>
        public MetaValidator(string? ParcelId, string? ReasonCode, string? Notes, string? ManualCode)
        {
            this._parcelId = ParcelId;
            this._reasonCode = ReasonCode;
            this._notes = Notes;
            this._manualCode = ManualCode;
        }

        /// <summary>
        /// Validates that all metadata fields are provided and contain at least one character.
        /// </summary>
        /// <returns>True if all strings are valid; otherwise, false.</returns>
        public override bool IsValid()
        {
            if (_parcelId == null || _parcelId.Length == 0)
            {
                ErrorMessage = $"Error: Invalid Input {Environment.NewLine}" +
                               $"Description: Parcel ID '{_parcelId}' is null or less than zero characters {Environment.NewLine}" +
                               $"ParcelID: {_parcelId} {Environment.NewLine}";
                return false;
            }
            if (_reasonCode == null || _reasonCode.Length == 0)
            {
                ErrorMessage = $"Error: Invalid Input {Environment.NewLine}" +
                               $"Description: ReasonCode '{_reasonCode}' is null or less than zero characters {Environment.NewLine}" +
                               $"ReasonCode: {_reasonCode} {Environment.NewLine}";
                return false;
            }
            if (_notes == null || _notes.Length == 0)
            {
                ErrorMessage = $"Error: Invalid Input {Environment.NewLine}" +
                               $"Description: Notes '{_notes}' is null or less than zero characters {Environment.NewLine}" +
                               $"Notes: {_notes} {Environment.NewLine}";
                return false;
            }
            if (_manualCode == null || _manualCode.Length == 0)
            {
                ErrorMessage = $"Error: Invalid Input {Environment.NewLine}" +
                               $"Description: ManualCode '{_manualCode}' is null or less than zero characters {Environment.NewLine}" +
                               $"ManualCode: {_manualCode} {Environment.NewLine}";
                return false;
            }

            ErrorMessage = string.Empty;
            return true;
        }
    }
}
