using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MudBlazor;
using TorqERP.DataModels;
using TorqERP.Services;
using Color = MudBlazor.Color;

namespace TorqERP.ViewModels
{
    public partial class WorkOrdersViewModel : ObservableObject
    {
        private readonly ApiService _apiService;
        private readonly ISnackbar _snackbar;

        public WorkOrdersViewModel(ApiService apiService, ISnackbar snackbar)
        {
            _apiService = apiService;
            _snackbar = snackbar;
        }

        [ObservableProperty] private List<WorkOrder> _workOrders = new();
        [ObservableProperty] private List<Vehicle> _vehicles = new();
        [ObservableProperty] private List<Product> _products = new();
        [ObservableProperty] private bool _isLoading = true;
        [ObservableProperty] private string _searchString = string.Empty;
        [ObservableProperty] private bool _isDialogVisible;
        [ObservableProperty] private bool _isEditMode;
        [ObservableProperty] private WorkOrder _currentWorkOrder = new();
        [ObservableProperty] private Vehicle? _selectedVehicle;
        [ObservableProperty] private int? _editingLineId;

        public DialogOptions DialogOptions { get; } = new() { MaxWidth = MaxWidth.Medium, FullWidth = true };

        public List<WorkOrderStatus> StatusOptions { get; } = new()
        {
            WorkOrderStatus.PENDING,
            WorkOrderStatus.IN_PROGRESS,
            WorkOrderStatus.CANCELLED
        };

        [RelayCommand]
        public async Task InitializeAsync()
        {
            await LoadWorkOrdersAsync();
            await LoadVehiclesAsync();
            await LoadProductsAsync();
        }

        [RelayCommand]
        public async Task LoadWorkOrdersAsync()
        {
            try
            {
                IsLoading = true;
                var result = await _apiService.GetWorkOrdersAsync();
                WorkOrders = result ?? new();
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Error loading work orders: {ex.Message}", Severity.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        public async Task LoadVehiclesAsync()
        {
            try
            {
                Vehicles = await _apiService.GetVehiclesAsync() ?? new();
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Error loading vehicles: {ex.Message}", Severity.Error);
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
                _snackbar.Add($"Error loading products: {ex.Message}", Severity.Error);
            }
        }

        [RelayCommand]
        public void OpenCreateDialog()
        {
            IsEditMode = false;
            CurrentWorkOrder = new WorkOrder();
            SelectedVehicle = null;
            EditingLineId = null;
            IsDialogVisible = true;
        }

        [RelayCommand]
        public void CloseDialog()
        {
            IsDialogVisible = false;
            EditingLineId = null;
        }

        [RelayCommand]
        public void OnRowClick(TableRowClickEventArgs<WorkOrder> args)
        {
            IsEditMode = true;
            CurrentWorkOrder = new WorkOrder
            {
                Id = args.Item.Id,
                OrderNumber = args.Item.OrderNumber,
                Description = args.Item.Description,
                Status = args.Item.Status,
                VehicleId = args.Item.VehicleId,
                CreatedAt = args.Item.CreatedAt,
                Lines = args.Item.Lines?.ToList() ?? new()
            };
            SelectedVehicle = Vehicles.FirstOrDefault(v => v.Id == CurrentWorkOrder.VehicleId);
            EditingLineId = null;
            IsDialogVisible = true;
        }

        public void OnLineRowClick(WorkOrderLine line)
        {
            if (line.Id == 0) return;
            if (IsOrderLocked) return;
            if (EditingLineId == line.Id) return;
            EditingLineId = line.Id;
            OnPropertyChanged(nameof(CurrentWorkOrder));
        }

        [RelayCommand]
        public async Task DeleteLineAsync(WorkOrderLine line)
        {
            if (IsOrderLocked)
            {
                _snackbar.Add("Cannot modify a completed order", Severity.Warning);
                return;
            }

            if (line.Id == 0)
            {
                CurrentWorkOrder.Lines.Remove(line);
                OnPropertyChanged(nameof(CurrentWorkOrder));
                return;
            }

            try
            {
                IsLoading = true;
                var success = await _apiService.DeleteWorkOrderLineAsync(line.Id);
                if (success)
                {
                    CurrentWorkOrder.Lines.Remove(line);
                    if (EditingLineId == line.Id) EditingLineId = null;
                    OnPropertyChanged(nameof(CurrentWorkOrder));
                    _snackbar.Add("Line removed successfully", Severity.Success);
                }
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Error removing line: {ex.Message}", Severity.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        public async Task SaveWorkOrderAsync()
        {
            if (SelectedVehicle == null)
            {
                _snackbar.Add("Select a vehicle", Severity.Warning);
                return;
            }

            CurrentWorkOrder.VehicleId = SelectedVehicle.Id;

            if (IsEditMode) await UpdateWorkOrderLogic();
            else await CreateWorkOrderLogic();
        }

        private async Task CreateWorkOrderLogic()
        {
            try
            {
                IsLoading = true;
                var createdOrder = await _apiService.CreateWorkOrderAsync(CurrentWorkOrder);

                if (createdOrder != null)
                {
                    foreach (var line in CurrentWorkOrder.Lines)
                    {
                        line.WorkOrderId = createdOrder.Id;
                        var savedLine = await _apiService.AddWorkOrderLineAsync(line);
                        if (savedLine != null) line.Id = savedLine.Id;
                    }
                    _snackbar.Add($"Order {createdOrder.OrderNumber} created successfully", Severity.Success);
                    CloseDialog();
                    await LoadWorkOrdersAsync();
                }
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Error: {ex.Message}", Severity.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task UpdateWorkOrderLogic()
        {
            try
            {
                IsLoading = true;
                var updateResult = await _apiService.UpdateWorkOrderAsync(CurrentWorkOrder.Id, CurrentWorkOrder);

                if (updateResult)
                {
                    var newLines = CurrentWorkOrder.Lines
                        .Where(l => l.Id == 0 && l.ProductId != 0)
                        .ToList();

                    foreach (var line in newLines)
                    {
                        line.WorkOrderId = CurrentWorkOrder.Id;
                        var savedLine = await _apiService.AddWorkOrderLineAsync(line);
                        if (savedLine != null) line.Id = savedLine.Id;
                    }

                    var editedLines = CurrentWorkOrder.Lines.Where(l => l.Id != 0).ToList();
                    foreach (var line in editedLines)
                        await _apiService.UpdateWorkOrderLineAsync(line);

                    var msg = newLines.Any()
                        ? $"Order updated {newLines.Count} new lines added"
                        : "Order updated successfully";
                    _snackbar.Add(msg, Severity.Success);
                    EditingLineId = null;
                    CloseDialog();
                    await LoadWorkOrdersAsync();
                }
                else
                {
                    _snackbar.Add("Failed to update order.", Severity.Error);
                }
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Error: {ex.Message}", Severity.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        public void OnProductSelected(WorkOrderLine line, Product selectedProduct)
        {
            if (selectedProduct == null) return;
            line.ProductId = selectedProduct.Id;
            line.Price = selectedProduct.SellPrice;
            OnPropertyChanged(nameof(CurrentWorkOrder));
        }

        [RelayCommand]
        public void AddEmptyLine()
        {
            CurrentWorkOrder.Lines.Add(new WorkOrderLine
            {
                WorkOrderId = CurrentWorkOrder.Id,
                Quantity = 1
            });
            OnPropertyChanged(nameof(CurrentWorkOrder));
        }

        public async Task<IEnumerable<Vehicle>> SearchVehicles(string value, CancellationToken token)
        {
            if (string.IsNullOrEmpty(value)) return Vehicles;
            return Vehicles.Where(v =>
                (v.Plate?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (v.Model?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        public async Task<IEnumerable<Product>> SearchProducts(string value, CancellationToken token)
        {
            if (!Products.Any()) await LoadProductsAsync();
            if (string.IsNullOrEmpty(value)) return Products;
            return Products.Where(p =>
                (p.Name?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false) ||
                (p.Sku?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false) ||
                p.Id.ToString().Contains(value));
        }

        public bool FilterWorkOrder(WorkOrder workOrder)
        {
            if (string.IsNullOrWhiteSpace(SearchString)) return true;
            return (workOrder.OrderNumber?.Contains(SearchString, StringComparison.OrdinalIgnoreCase) ?? false) ||
                   (workOrder.Description?.Contains(SearchString, StringComparison.OrdinalIgnoreCase) ?? false) ||
                   workOrder.Status.ToString().Contains(SearchString, StringComparison.OrdinalIgnoreCase);
        }

        public bool CanInvoice =>IsEditMode && CurrentWorkOrder.Status != WorkOrderStatus.COMPLETED &&
            CurrentWorkOrder.Status != WorkOrderStatus.CANCELLED;

        public bool IsOrderLocked => CurrentWorkOrder.Status == WorkOrderStatus.COMPLETED;

        public bool HasPendingLines => CurrentWorkOrder.Lines.Any(l => l.Id == 0 && l.ProductId == 0);

        public static (Color color, string label) GetStatusDisplay(WorkOrderStatus status) => status switch
        {
            WorkOrderStatus.PENDING => (Color.Warning, "Pending"),
            WorkOrderStatus.IN_PROGRESS => (Color.Info, "In Progress"),
            WorkOrderStatus.COMPLETED => (Color.Success, "Completed"),
            WorkOrderStatus.CANCELLED => (Color.Error, "Cancelled"),
            _ => (Color.Default, status.ToString())
        };

        [RelayCommand]
        public async Task ConvertToInvoiceAsync()
        {
            try
            {
                IsLoading = true;
                var invoice = await _apiService.ConvertToInvoiceAsync(CurrentWorkOrder.Id);

                if (invoice != null)
                {
                    _snackbar.Add($"Invoice {invoice.InvoiceNumber} generated successfully", Severity.Success);
                    await LoadWorkOrdersAsync();
                    CloseDialog();
                }
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Error generating invoice: {ex.Message}", Severity.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }
    }
}