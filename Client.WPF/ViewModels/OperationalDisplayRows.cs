using System;
using Client.WPF.Infrastructure;
using Server.DTOs;
using Server.Models;

namespace Client.WPF.ViewModels
{
    public sealed class ReservationDisplayRow : Client.WPF.Infrastructure.ObservableObject
    {
        private string _pendingStatus;

        public ReservationDisplayRow(Reservation reservation, int rowNumber, bool canManageStatus)
        {
            Reservation = reservation;
            RowNumber = rowNumber;
            CanManageStatus = canManageStatus;
            _pendingStatus = IsTerminal ? Status : "FULFILLED";
        }

        public Reservation Reservation { get; }

        public int RowNumber { get; }

        public string Id => Reservation?.Id ?? string.Empty;

        public string MemberName => Reservation?.UserSnapshot?.Name ?? "N/A";

        public string MemberEmail => Reservation?.UserSnapshot?.Email ?? "N/A";

        public string BookTitle => Reservation?.BookSnapshot?.Title ?? "N/A";

        public string BookAuthor => Reservation?.BookSnapshot?.Author ?? "N/A";

        public string BookIsbn => Reservation?.BookSnapshot?.Isbn ?? "N/A";

        public string Status => Reservation?.Status ?? "N/A";

        public string StatusKey => ViewModelCollectionHelpers.Normalize(Status);

        public string StatusLabel => ViewModelCollectionHelpers.ToDisplayLabel(Status);

        public DateTime RequestedAt => Reservation?.RequestedAt ?? DateTime.MinValue;

        public DateTime? ReservedUntil => Reservation?.ReservedUntil;

        public DateTime? PendingExpiresAt => Reservation?.PendingExpiresAt;

        public DateTime? DisplayExpiry => ViewModelCollectionHelpers.GetReservationDisplayExpiry(Reservation);

        public string DisplayExpiryLabel => DisplayExpiry != null
            ? DisplayExpiry.Value.ToString("dd MMM yyyy HH:mm")
            : "N/A";

        public bool CanManageStatus { get; }

        public bool IsTerminal => ViewModelCollectionHelpers.IsClosedReservation(Status);

        public string PendingStatus
        {
            get => _pendingStatus;
            set
            {
                if (SetProperty(ref _pendingStatus, value))
                {
                    OnPropertyChanged(nameof(CanApplyUpdate));
                }
            }
        }

        public bool CanApplyUpdate
        {
            get
            {
                var next = ViewModelCollectionHelpers.Normalize(PendingStatus);
                return CanManageStatus
                    && !IsTerminal
                    && (next == "fulfilled" || next == "cancelled")
                    && !string.Equals(next, StatusKey, StringComparison.OrdinalIgnoreCase);
            }
        }

        public string SearchBlob => string.Join(
            " ",
            new[]
            {
                MemberName,
                MemberEmail,
                BookTitle,
                BookAuthor,
                BookIsbn,
                StatusLabel
            }).ToLowerInvariant();
    }

    public sealed class FineRecordDisplayRow
    {
        public FineRecordDisplayRow(FineRecordDto record, int rowNumber, int relatedUnpaidRows, double relatedUnpaidAmount)
        {
            Record = record;
            RowNumber = rowNumber;
            RelatedUnpaidRows = relatedUnpaidRows;
            RelatedUnpaidAmount = relatedUnpaidAmount;
        }

        public FineRecordDto Record { get; }

        public int RowNumber { get; }

        public string Id => Record?.Id ?? string.Empty;

        public string BorrowId => Record?.BorrowId ?? string.Empty;

        public string MemberName => Record?.User?.Name ?? "N/A";

        public string MemberEmail => Record?.User?.Email ?? "N/A";

        public string BookTitle => Record?.Book?.Title ?? "N/A";

        public string BookAuthor => Record?.Book?.Author ?? "N/A";

        public string FineType => Record?.FineType ?? "N/A";

        public string FineTypeKey => ViewModelCollectionHelpers.Normalize(FineType);

        public string FineTypeLabel => ViewModelCollectionHelpers.ToDisplayLabel(FineType);

        public double FineAmount => Record?.FineAmount ?? 0;

        public bool IsPaid => Record != null && Record.IsPaid;

        public string PaymentStatusKey => IsPaid ? "paid" : "unpaid";

        public string PaymentStatusLabel => IsPaid ? "Paid" : "Unpaid";

        public DateTime CreatedAt => Record?.CreatedAt ?? DateTime.MinValue;

        public DateTime? PaidAt => Record?.PaidAt;

        public string PaymentMethod => string.IsNullOrWhiteSpace(Record?.PaymentMethod) ? "N/A" : Record.PaymentMethod;

        public string PaymentMethodKey => ViewModelCollectionHelpers.Normalize(PaymentMethod);

        public string PaymentMethodLabel => ViewModelCollectionHelpers.ToDisplayLabel(PaymentMethod);

        public string CollectedByLabel
        {
            get
            {
                if (Record?.CollectedBy == null)
                {
                    return "N/A";
                }

                var role = string.IsNullOrWhiteSpace(Record.CollectedBy.Role)
                    ? "staff"
                    : Record.CollectedBy.Role;
                return string.Format(
                    "{0} ({1})",
                    string.IsNullOrWhiteSpace(Record.CollectedBy.Name) ? "Library Staff" : Record.CollectedBy.Name,
                    ViewModelCollectionHelpers.ToDisplayLabel(role));
            }
        }

        public int RelatedUnpaidRows { get; }

        public double RelatedUnpaidAmount { get; }

        public string RelatedUnpaidSummary
        {
            get
            {
                if (RelatedUnpaidRows <= 0)
                {
                    return "No linked rows";
                }

                return string.Format("{0} unpaid row(s)", RelatedUnpaidRows);
            }
        }

        public string SearchBlob => string.Join(
            " ",
            new[]
            {
                MemberName,
                MemberEmail,
                BookTitle,
                BookAuthor,
                BorrowId,
                FineTypeLabel,
                PaymentMethodLabel
            }).ToLowerInvariant();
    }
}
