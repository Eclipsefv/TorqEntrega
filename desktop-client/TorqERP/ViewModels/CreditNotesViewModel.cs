using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MudBlazor;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TorqERP.DataModels;
using TorqERP.Services;
using Color = MudBlazor.Color;

namespace TorqERP.ViewModels
{
    public partial class CreditNotesViewModel : ObservableObject
    {
        private readonly ApiService _apiService;
        private readonly ISnackbar _snackbar;
        public readonly CultureInfo EuroCulture = CultureInfo.GetCultureInfo("es-ES");

        //lists and ui management
        [ObservableProperty] private List<CreditNote> _creditNotes = new();
        [ObservableProperty] private List<Supplier> _suppliers = new();
        [ObservableProperty] private List<DeliveryNote> _deliveryNotes = new();
        [ObservableProperty] private List<Product> _products = new();
        [ObservableProperty] private bool _isLoading = true;
        [ObservableProperty] private string _searchString = string.Empty;

        //dialog control
        [ObservableProperty] private bool _isNoteDialogVisible;
        [ObservableProperty] private bool _isEditMode;
        [ObservableProperty] private CreditNote _currentNote = new();
        [ObservableProperty] private Supplier? _selectedSupplier;
        [ObservableProperty] private DeliveryNote? _selectedDeliveryNote;

        public DialogOptions NoteDialogOptions { get; } = new() { MaxWidth = MaxWidth.Large, FullWidth = true };

        public List<CreditNoteStatus> StatusOptions { get; } = new()
        {
            CreditNoteStatus.PENDING,
            CreditNoteStatus.CONFIRMED,
            CreditNoteStatus.CANCELLED
        };

        public CreditNotesViewModel(ApiService apiService, ISnackbar snackbar)
        {
            _apiService = apiService ?? throw new ArgumentNullException(nameof(apiService));
            _snackbar = snackbar;
        }

        [RelayCommand]
        public async Task InitializeAsync()
        {
            await Task.WhenAll(LoadCreditNotesAsync(), LoadSuppliersAsync(), LoadProductsAsync());
        }

        [RelayCommand]
        public async Task LoadCreditNotesAsync()
        {
            try
            {
                IsLoading = true;
                CreditNotes = await _apiService.GetCreditNotesAsync() ?? new();
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Failed to retrieve credit notes database records: {ex.Message}", Severity.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        public async Task LoadSuppliersAsync()
        {
            try
            {
                Suppliers = await _apiService.GetSuppliersAsync() ?? new();
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Supplier directory failure: {ex.Message}", Severity.Error);
            }
        }

        [RelayCommand]
        public async Task LoadProductsAsync()
        {
            try
            {
                Products = await _apiService.GetProductsAsync() ?? new();
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Item master catalog failure: {ex.Message}", Severity.Error);
            }
        }

        [RelayCommand]
        public void OpenCreateDialog()
        {
            IsEditMode = false;
            CurrentNote = new CreditNote { Date = DateTime.Today };
            SelectedSupplier = null;
            SelectedDeliveryNote = null;
            DeliveryNotes = new();
            IsNoteDialogVisible = true;
        }

        [RelayCommand]
        public void CloseDialog() => IsNoteDialogVisible = false;

        [RelayCommand]
        public async Task OnRowClick(TableRowClickEventArgs<CreditNote> args)
        {
            var targetRow = args.Item;
            if (targetRow == null) return;

            IsEditMode = true;

            CurrentNote = new CreditNote
            {
                Id = targetRow.Id,
                InternalNumber = targetRow.InternalNumber,
                SupplierCreditNumber = targetRow.SupplierCreditNumber,
                Status = targetRow.Status,
                SupplierId = targetRow.SupplierId,
                DeliveryNoteId = targetRow.DeliveryNoteId,
                Date = targetRow.Date,
                Notes = targetRow.Notes,
                Lines = targetRow.Lines?.ToList() ?? new(),
                Subtotal = targetRow.Subtotal,
                TaxTotal = targetRow.TaxTotal,
                Total = targetRow.Total
            };

            SelectedSupplier = Suppliers.FirstOrDefault(s => s.Id == targetRow.SupplierId);
            IsNoteDialogVisible = true;

            await LoadCreditNoteDetailsAsync(targetRow.Id);
        }

        [RelayCommand]
        public void AddEmptyLine()
        {
            CurrentNote.Lines.Add(new CreditNoteLine
            {
                CreditNoteId = CurrentNote.Id,
                Quantity = 1,
                TaxRate = 21.0m 
            });
            OnPropertyChanged(nameof(CurrentNote));
        }

        [RelayCommand]
        public async Task SaveNoteAsync()
        {
            if (SelectedSupplier == null)
            {
                _snackbar.Add("Please specify a supplier before proceeding.", Severity.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(CurrentNote.SupplierCreditNumber))
            {
                _snackbar.Add("Supplier invoice reference token missing.", Severity.Warning);
                return;
            }

            try
            {
                IsLoading = true;
                CurrentNote.SupplierId = SelectedSupplier.Id;

                if (!IsEditMode)
                {
                    var created = await _apiService.CreateCreditNoteAsync(CurrentNote);
                    if (created != null)
                    {
                        foreach (var targetLine in CurrentNote.Lines)
                        {
                            targetLine.CreditNoteId = created.Id;
                            await _apiService.AddCreditNoteLineAsync(targetLine);
                        }
                        _snackbar.Add($"Credit note {created.InternalNumber} successfully recorded. Stock adjustments calculated.", Severity.Success);
                        CloseDialog();
                        await LoadCreditNotesAsync();
                    }
                }
                else
                {
                    var pendingLines = CurrentNote.Lines.Where(l => l.Id == 0).ToList();

                    if (await _apiService.UpdateCreditNoteAsync(CurrentNote))
                    {
                        foreach (var targetLine in pendingLines)
                        {
                            targetLine.CreditNoteId = CurrentNote.Id;
                            await _apiService.AddCreditNoteLineAsync(targetLine);
                        }

                        _snackbar.Add(pendingLines.Any()
                            ? $"Changes committed. Added {pendingLines.Count} unlinked rows to record history."
                            : "Saved current changes with no operational modifications to item items.", Severity.Success);

                        CloseDialog();
                        await LoadCreditNotesAsync();
                    }
                }
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Fatal transaction rollback: {ex.Message}", Severity.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task LoadDeliveryNotesForSupplierAsync(int supplierId)
        {
            try
            {
                var response = await _apiService.GetDeliveryNotesAsync() ?? new();
                DeliveryNotes = response.Where(n => n.SupplierId == supplierId).ToList();
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Failed to cross-reference matching supplier logistics records: {ex.Message}", Severity.Error);
            }
        }

        public async Task<IEnumerable<Supplier>> SearchSuppliers(string value, CancellationToken token)
        {
            if (string.IsNullOrEmpty(value)) return Suppliers;
            return Suppliers.Where(s =>
                (s.Name?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (s.Cif?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        public async Task<IEnumerable<DeliveryNote>> SearchDeliveryNotes(string value, CancellationToken token)
        {
            if (string.IsNullOrEmpty(value)) return DeliveryNotes;
            return DeliveryNotes.Where(n =>
                n.InternalNumber.Contains(value, StringComparison.OrdinalIgnoreCase) ||
                n.SupplierNoteNumber.Contains(value, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<IEnumerable<Product>> SearchProducts(string value, CancellationToken token)
        {
            if (!Products.Any()) await LoadProductsAsync();

            //supplier credits only cover tangible ITEM types services are excluded.
            if (string.IsNullOrEmpty(value)) return Products.Where(p => p.Type == ProductType.ITEM);

            return Products.Where(p =>
                p.Type == ProductType.ITEM &&
                ((p.Name?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false) ||
                 (p.Sku?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false)));
        }

        public void OnProductSelected(CreditNoteLine line, Product selectedProduct)
        {
            if (selectedProduct == null) return;

            line.ProductId = selectedProduct.Id;
            line.UnitCost = selectedProduct.BuyPrice;
            line.TaxRate = selectedProduct.TaxRate;

            RecalculateLineTotals();
            OnPropertyChanged(nameof(CurrentNote));
        }

        public void RecalculateLineTotals()
        {
            decimal runningSubtotal = 0, runningTax = 0;

            foreach (var activeLine in CurrentNote.Lines)
            {
                var grossBaseValue = activeLine.UnitCost * (decimal)activeLine.Quantity;
                var adjustedNetValue = grossBaseValue - (grossBaseValue * activeLine.Discount / 100);
                var rowTaxYield = adjustedNetValue * (activeLine.TaxRate / 100);

                activeLine.LineTotal = adjustedNetValue + rowTaxYield;

                runningSubtotal += adjustedNetValue;
                runningTax += rowTaxYield;
            }

            CurrentNote.Subtotal = runningSubtotal;
            CurrentNote.TaxTotal = runningTax;
            CurrentNote.Total = runningSubtotal + runningTax;
            OnPropertyChanged(nameof(CurrentNote));
        }

        public bool FilterCreditNote(CreditNote note)
        {
            if (string.IsNullOrWhiteSpace(SearchString)) return true;

            return note.InternalNumber.Contains(SearchString, StringComparison.OrdinalIgnoreCase) ||
                   note.SupplierCreditNumber.Contains(SearchString, StringComparison.OrdinalIgnoreCase) ||
                   note.Status.ToString().Contains(SearchString, StringComparison.OrdinalIgnoreCase) ||
                   (note.Supplier?.Name?.Contains(SearchString, StringComparison.OrdinalIgnoreCase) ?? false);
        }

        partial void OnSelectedSupplierChanged(Supplier? value)
        {
            if (value != null)
            {
                CurrentNote.SupplierId = value.Id;
                SelectedDeliveryNote = null; //unbind log order context instantly if vendor shifts
                CurrentNote.DeliveryNoteId = null;
                _ = LoadDeliveryNotesForSupplierAsync(value.Id);
            }
        }

        partial void OnSelectedDeliveryNoteChanged(DeliveryNote? value)
        {
            CurrentNote.DeliveryNoteId = value?.Id;
        }

        private async Task LoadCreditNoteDetailsAsync(int noteId)
        {
            try
            {
                var trackingPayload = await _apiService.GetCreditNoteByIdAsync(noteId);
                if (trackingPayload?.Lines != null)
                {
                    CurrentNote.Lines = trackingPayload.Lines;
                    OnPropertyChanged(nameof(CurrentNote));
                }
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Mapping exception during line entity collection load: {ex.Message}", Severity.Error);
            }
        }

        public static (Color color, string label) GetStatusDisplay(CreditNoteStatus status) => status switch
        {
            CreditNoteStatus.PENDING => (Color.Warning, "Pending"),
            CreditNoteStatus.CONFIRMED => (Color.Success, "Confirmed"),
            CreditNoteStatus.CANCELLED => (Color.Error, "Cancelled"),
            _ => (Color.Default, status.ToString())
        };
    }
}