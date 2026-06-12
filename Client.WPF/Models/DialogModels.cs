using System;
using System.Collections.ObjectModel;
using System.Linq;
using Client.WPF.Infrastructure;
using Server.DTOs;
using Server.Models;

namespace Client.WPF.Models
{
    public sealed class ReturnBorrowDialogResult
    {
        public string Email { get; set; }

        public string ReturnOutcome { get; set; }

        public int? ConditionAtReturn { get; set; }

        public string Description { get; set; }
    }

    public sealed class OrderLineInput : ObservableObject
    {
        private string _title;
        private string _author;
        private string _quantityText = "1";

        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        public string Author
        {
            get => _author;
            set => SetProperty(ref _author, value);
        }

        public string QuantityText
        {
            get => _quantityText;
            set => SetProperty(ref _quantityText, value);
        }
    }

    public sealed class OrderWorkflowItem : ObservableObject
    {
        private string _title;
        private string _author;
        private int _requestedQuantity;
        private int _availableQuantity;
        private double _pricePerUnit;
        private string _itemStatus;
        private string _note;

        public string Title
        {
            get => _title;
            set => SetProperty(ref _title, value);
        }

        public string Author
        {
            get => _author;
            set => SetProperty(ref _author, value);
        }

        public int RequestedQuantity
        {
            get => _requestedQuantity;
            set => SetProperty(ref _requestedQuantity, value);
        }

        public string ItemStatus
        {
            get => _itemStatus;
            set
            {
                if (SetProperty(ref _itemStatus, value))
                {
                    OnPropertyChanged(nameof(ItemStatusKey));
                    OnPropertyChanged(nameof(ItemStatusLabel));
                }
            }
        }

        public string Note
        {
            get => _note;
            set => SetProperty(ref _note, value);
        }

        public int AvailableQuantity
        {
            get => _availableQuantity;
            set => SetProperty(ref _availableQuantity, value);
        }

        public double PricePerUnit
        {
            get => _pricePerUnit;
            set => SetProperty(ref _pricePerUnit, value);
        }

        public string ItemStatusKey => (ItemStatus ?? string.Empty).Trim().ToLowerInvariant();

        public string ItemStatusLabel
        {
            get
            {
                if (string.IsNullOrWhiteSpace(ItemStatus))
                {
                    return "Unknown";
                }

                var normalized = ItemStatus.Replace("_", " ").Trim().ToLowerInvariant();
                return string.Join(" ", normalized.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(token => char.ToUpperInvariant(token[0]) + token.Substring(1)));
            }
        }

        public OrderItem ToOrderItem()
        {
            return new OrderItem
            {
                Title = Title,
                Author = Author,
                RequestedQuantity = RequestedQuantity,
                AvailableQuantity = AvailableQuantity,
                PricePerUnit = PricePerUnit,
                ItemStatus = ItemStatus,
                Note = Note
            };
        }
    }

    public sealed class CopyEditorItem : ObservableObject
    {
        private int _conditionLevel;
        private string _status;
        private string _section;
        private string _shelfNo;

        public string Id { get; set; }

        public string CopyCode { get; set; }

        public int ConditionLevel
        {
            get => _conditionLevel;
            set => SetProperty(ref _conditionLevel, value);
        }

        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        public string Section
        {
            get => _section;
            set => SetProperty(ref _section, value);
        }

        public string ShelfNo
        {
            get => _shelfNo;
            set => SetProperty(ref _shelfNo, value);
        }
    }

    public sealed class ChoiceDialogOption
    {
        public string Value { get; set; }

        public string Label { get; set; }

        public override string ToString()
        {
            return Label ?? Value ?? string.Empty;
        }
    }

    public sealed class ChoiceDialogResult
    {
        public string Value { get; set; }

        public string Label { get; set; }
    }

    public sealed class DialogCollection<T> : ObservableCollection<T>
    {
        public DialogCollection()
        {
        }

        public DialogCollection(System.Collections.Generic.IEnumerable<T> items)
            : base(items)
        {
        }
    }
}
