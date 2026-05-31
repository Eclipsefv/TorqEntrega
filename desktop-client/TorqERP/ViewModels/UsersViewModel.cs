using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MudBlazor;
using TorqERP.DataModels;
using TorqERP.Services;

/*
 * I want to explain the ViewModel architecture I followed througouht the project cause it's basically this but upscaled in the case of bigger more functional windows.
 * You will see a lot of JsonConverters and/or serialization/deserialization, this is the API's fault, as I've chosen to use NodeJS instead of ASP.NET because I'm much more familiarized with NodeJS
 * ASP.NET API's return the data as straight up C# classes so you don't need mapping and/or serialization of any kind, Node uses JSON strings so you have to deserialize the String into a C# class to
 * be able to use it here.
 * 
 * Apart from the standard EntityFramework Keywords you will see in the C# model like [DatabaseGenerated(DatabaseGeneratedOption.Identity)] which are basically instructions for the DB (this one tells the DB to 
 * generate an autoincremental value each time a register is created)
 * Common instructions you will see are [JsonPropertyName("X")] wich tells the C# class to look for the atribute named X on deserialization and assign it to that variable, its a unifier of sort.
 * 
 * I want to explain the 2 instructions you will see the most, these are MVVMToolkit instructions [ObservableProperty] and [RelayCommand], MVVM Toolkit is the recommended and official tool microsoft offers
 * to make .NET code MVVM projects more bearable and save tens of line sof code
 * 
 * In Vanilla C# you need to implement methods like INotifyPropertyChanged, but with [ObservableProperty] you just assign it to a variable and on compilation a private variable (VERY IMPORTANT TO FOLLOW STANDARD C#
 *  CONVENTIONS AND USE _For private variables) it reads the _variable and generates a Name property in pascal case with integrated logic, that's why in @bind-value on the VM we don't use "VM._users" for the data context but
 *  VM.Users instead.
 *  
 *  [RelayCommand] is our bridge instead, to follow proper Microsoft MVVM guidelines documentation says you must not (*although its technically possible ask me how I know*) directly invoke methods, you must use ICommand instead.
 *  [RelayCommand] over a function automatically generates a PUBLIC command adding "Command" (always PascalCase in c#) to the method name, you will thus ask "¿Why is the call in the razor called DeleteUserCommand and not DeleteUserAsyncCommand
 *  following what you yourself said?". Simple, I emphasised using standard and correct C# coding practices and even mentioned so in the project documentation because these libraries and packages like MVVM and Blazor are designed for that,
 *  MVVM Toolkit reads your method with [RelayCommand] over it and if it ends in "Async" like official Microsoft guidelines say for the ViewModel side says "This is correct but will be redundant on the UI" so it replaces Async with Command as
 *  Async termination is redundant on the UI
 *  
 *  If you haven't there is an explanation of the standard UI logic I use in this project on Users.razor
 */

namespace TorqERP.ViewModels
{
    public partial class UsersViewModel : ObservableObject
    {
        private readonly ApiService _apiService;
        private readonly ISnackbar _snackbar;
        private readonly IDialogService _dialogService;

        public UsersViewModel(ApiService apiService, ISnackbar snackbar, IDialogService dialogService)
        {
            _apiService = apiService;
            _snackbar = snackbar;
            _dialogService = dialogService;
        }

        [ObservableProperty]
        private List<User> _users = new();

        [ObservableProperty]
        private bool _isLoading = true;

        [ObservableProperty]
        private string _searchString = string.Empty;

        [ObservableProperty]
        private bool _isDialogVisible;

        [ObservableProperty]
        private User _currentUser = new();

        public DialogOptions DialogOptions { get; } = new() { MaxWidth = MaxWidth.Small, FullWidth = true };

        [RelayCommand]
        public async Task InitializeAsync() => await LoadUsersAsync();

        [RelayCommand]
        public async Task LoadUsersAsync()
        {
            try
            {
                IsLoading = true;
                var result = await _apiService.GetUsersAsync();
                Users = result ?? new List<User>();
            }
            catch (Exception ex)
            {
                _snackbar.Add($"Error loading users: {ex.Message}", Severity.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        public void OpenCreateDialog()
        {
            CurrentUser = new User { Role = UserRole.USER };
            IsDialogVisible = true;
        }

        [RelayCommand]
        public void CloseDialog() => IsDialogVisible = false;

        [RelayCommand]
        public async Task CreateUserAsync()
        {
            if (string.IsNullOrWhiteSpace(CurrentUser.Email) || string.IsNullOrWhiteSpace(CurrentUser.Password))
            {
                _snackbar.Add("Email and/or password are required", Severity.Warning);
                return;
            }

            await CreateUserLogic();
        }

        private async Task CreateUserLogic()
        {
            try
            {
                if (await _apiService.CreateUserAsync(CurrentUser))
                {
                    _snackbar.Add("User created successfully", Severity.Success);
                    await LoadUsersAsync();
                    CloseDialog();
                }
            }
            catch (Exception ex)
            {
                _snackbar.Add(ex.Message, Severity.Error);
            }
        }

        [RelayCommand]
        public async Task DeleteUserAsync(User user)
        {
            bool? result = await _dialogService.ShowMessageBox(
                "IMPORTANT",
                $"You are going to deactivate {user.Username} proceed?",
                yesText: "Delete", cancelText: "Cancel");

            if (result == true)
            {
                try
                {
                    if (await _apiService.DeleteUserAsync(user.Id))
                    {
                        _snackbar.Add("User deactivated successfully", Severity.Success);
                        await LoadUsersAsync();
                    }
                    else
                    {
                        _snackbar.Add("Error on deactivation", Severity.Error);
                    }
                }
                catch (Exception ex)
                {
                    _snackbar.Add(ex.Message, Severity.Error);
                }
            }
        }

        public bool FilterUser(User user)
        {
            if (string.IsNullOrWhiteSpace(SearchString)) return true;
            return (user.Email?.Contains(SearchString, StringComparison.OrdinalIgnoreCase) ?? false) ||
                   (user.Username?.Contains(SearchString, StringComparison.OrdinalIgnoreCase) ?? false) ||
                   user.Role.ToString().Contains(SearchString, StringComparison.OrdinalIgnoreCase);
        }
    }
}