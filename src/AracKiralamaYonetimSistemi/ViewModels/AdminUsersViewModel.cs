using System;
using System.Globalization;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AracKiralamaYonetimSistemi.Models;
using AracKiralamaYonetimSistemi.Services;
using AracKiralamaYonetimSistemi.Services.Interfaces;

namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Kullanıcı yönetimi tablosundaki tek bir hesabı rol/durum rozeti metin ve renkleriyle temsil eder.
/// </summary>
public class UserRow
{
    private static readonly IBrush AdminBrush = SolidColorBrush.Parse("#7C3AED");
    private static readonly IBrush StaffBrush = SolidColorBrush.Parse("#2563EB");
    private static readonly IBrush CustomerBrush = SolidColorBrush.Parse("#0F766E");
    private static readonly IBrush ActiveBrush = SolidColorBrush.Parse("#16A34A");
    private static readonly IBrush InactiveBrush = SolidColorBrush.Parse("#64748B");

    public User User { get; }
    public bool IsSelf { get; }

    public int Id => User.Id;
    public string FullName => User.FullName;
    public string Email => User.Email;
    public string Phone => User.Phone;
    public UserRole Role => User.Role;
    public string RoleText => UserManagementService.ToDisplayText(User.Role);
    public IBrush RoleBrush => User.Role switch
    {
        UserRole.Admin => AdminBrush,
        UserRole.Staff => StaffBrush,
        _ => CustomerBrush
    };

    public bool IsActive => User.IsActive;
    public string StatusText => User.IsActive ? "Aktif" : "Pasif";
    public IBrush StatusBrush => User.IsActive ? ActiveBrush : InactiveBrush;
    public string CreatedAtText => User.CreatedAt.ToString("dd.MM.yyyy");
    public string DisplayName => IsSelf ? $"{User.FullName} (siz)" : User.FullName;

    public UserRow(User user, bool isSelf)
    {
        User = user;
        IsSelf = isSelf;
    }
}

/// <summary>
/// Yöneticinin kullanıcıları listelediği, rol atadığı, personel ekleyip kaldırdığı ve pasif hesapları
/// yeniden aktifleştirdiği kullanıcı yönetimi ekranını yönetir.
/// </summary>
public partial class AdminUsersViewModel : ViewModelBase
{
    private static readonly CultureInfo TrCulture = new("tr-TR");
    private readonly IUserManagementService _userService;
    private readonly Action<string, bool, bool> _showNotification;
    private readonly Action<string, string, Action> _showConfirmation;
    private List<User> _allUsers = new();

    public ObservableCollection<UserRow> Users { get; } = new();

    public List<string> RoleFilterOptions { get; } = new() { "Tümü", "Müşteri", "Personel", "Yönetici", "Pasif Hesaplar" };
    public List<string> RoleOptions { get; } = new() { "Müşteri", "Personel", "Yönetici" };

    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _customerCount;
    [ObservableProperty] private int _staffCount;
    [ObservableProperty] private int _adminCount;
    [ObservableProperty] private string _inactiveText = string.Empty;

    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string _selectedRoleFilter = "Tümü";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private int _visibleCount;

    [ObservableProperty] private bool _isAddStaffOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyPropertyChangedFor(nameof(HasNoSelection))]
    [NotifyPropertyChangedFor(nameof(CanEditSelected))]
    [NotifyPropertyChangedFor(nameof(IsSelfSelected))]
    [NotifyPropertyChangedFor(nameof(CanRemoveSelected))]
    [NotifyPropertyChangedFor(nameof(CanReactivateSelected))]
    private UserRow? _selectedUser;

    [ObservableProperty] private string _selectedRoleOption = "Müşteri";

    // Yeni personel formu
    [ObservableProperty] private string _newFullName = string.Empty;
    [ObservableProperty] private string _newEmail = string.Empty;
    [ObservableProperty] private string _newPhone = string.Empty;
    [ObservableProperty] private string _newPassword = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNewStaffError))]
    private string _newStaffError = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsEmpty => VisibleCount == 0;
    public bool HasSelection => SelectedUser is not null;
    public bool HasNoSelection => SelectedUser is null;
    public bool IsSelfSelected => SelectedUser?.IsSelf == true;
    public bool CanEditSelected => SelectedUser is not null && !SelectedUser.IsSelf;
    public bool CanRemoveSelected => SelectedUser is { Role: UserRole.Staff, IsActive: true, IsSelf: false };
    public bool CanReactivateSelected => SelectedUser is { IsActive: false };
    public bool HasNewStaffError => !string.IsNullOrWhiteSpace(NewStaffError);
    public bool IsNotBusy => !IsBusy;

    public AdminUsersViewModel() : this(new UserManagementService(), (_, _, _) => { }, (_, _, _) => { })
    {
    }

    public AdminUsersViewModel(
        IUserManagementService userService,
        Action<string, bool, bool> showNotification,
        Action<string, string, Action> showConfirmation)
    {
        _userService = userService;
        _showNotification = showNotification;
        _showConfirmation = showConfirmation;

        _ = LoadAsync();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilters(SelectedUser?.Id);
    partial void OnSelectedRoleFilterChanged(string value) => ApplyFilters(SelectedUser?.Id);

    partial void OnSelectedUserChanged(UserRow? value)
    {
        if (value is not null)
            SelectedRoleOption = value.RoleText;
    }

    /// <summary>Tüm kullanıcıları yükler ve rol sayaçlarını günceller.</summary>
    [RelayCommand]
    public async Task LoadAsync()
    {
        var keepId = SelectedUser?.Id;
        _allUsers = await _userService.GetAllUsersAsync();

        TotalCount = _allUsers.Count;
        CustomerCount = _allUsers.Count(u => u.Role == UserRole.Customer);
        StaffCount = _allUsers.Count(u => u.Role == UserRole.Staff);
        AdminCount = _allUsers.Count(u => u.Role == UserRole.Admin);
        var inactive = _allUsers.Count(u => !u.IsActive);
        InactiveText = inactive > 0 ? $"{inactive} pasif hesap" : "Tüm hesaplar aktif";

        ApplyFilters(keepId);
    }

    private void ApplyFilters(int? keepSelectedId)
    {
        var currentUserId = SessionService.Instance.CurrentUser?.Id;
        IEnumerable<User> query = _allUsers;

        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            var term = SearchText.Trim();
            query = query.Where(u =>
                u.FullName.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                u.Email.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                u.Phone.Contains(term, StringComparison.CurrentCultureIgnoreCase));
        }

        query = SelectedRoleFilter switch
        {
            "Müşteri" => query.Where(u => u.Role == UserRole.Customer),
            "Personel" => query.Where(u => u.Role == UserRole.Staff),
            "Yönetici" => query.Where(u => u.Role == UserRole.Admin),
            "Pasif Hesaplar" => query.Where(u => !u.IsActive),
            _ => query
        };

        Users.Clear();
        foreach (var user in query.OrderBy(u => u.Role == UserRole.Admin ? 0 : u.Role == UserRole.Staff ? 1 : 2).ThenBy(u => u.FullName))
            Users.Add(new UserRow(user, user.Id == currentUserId));

        VisibleCount = Users.Count;
        SelectedUser = keepSelectedId.HasValue ? Users.FirstOrDefault(u => u.Id == keepSelectedId.Value) : null;
    }

    [RelayCommand]
    private void ClearFilters()
    {
        SearchText = string.Empty;
        SelectedRoleFilter = "Tümü";
    }

    [RelayCommand]
    private void FilterBy(string role)
    {
        SelectedRoleFilter = role;
    }

    [RelayCommand]
    private void ClearSelection()
    {
        SelectedUser = null;
    }

    /// <summary>Seçili kullanıcıya yeni rolü onay penceresinden sonra atar.</summary>
    [RelayCommand]
    private void RequestAssignRole()
    {
        if (SelectedUser is not { IsSelf: false } target)
            return;

        var newRole = SelectedRoleOption switch
        {
            "Personel" => UserRole.Staff,
            "Yönetici" => UserRole.Admin,
            _ => UserRole.Customer
        };

        if (newRole == target.Role)
        {
            _showNotification($"{target.FullName} zaten '{target.RoleText}' rolüne sahip.", false, false);
            return;
        }

        _showConfirmation(
            "Rol Ata",
            $"{target.FullName} kullanıcısının rolü '{target.RoleText}' → '{SelectedRoleOption}' olarak değiştirilecek. Kullanıcı bir sonraki girişinde yalnızca yeni rolünün ekranlarını görecektir.",
            async () => await RunAsync(admin => _userService.AssignRoleAsync(target.Id, newRole, admin)));
    }

    /// <summary>Seçili personeli onay penceresinden sonra kaldırır veya geçmiş kaydı varsa pasifleştirir.</summary>
    [RelayCommand]
    private void RequestRemoveStaff()
    {
        if (!CanRemoveSelected || SelectedUser is null)
            return;

        var target = SelectedUser;
        _showConfirmation(
            "Personeli Kaldır",
            $"{target.FullName} adlı personeli kaldırmak istediğinize emin misiniz?\n\n(Onay veya teslim/iade kaydı varsa veri bütünlüğü için hesap silinmeyip pasifleştirilecektir.)",
            async () => await RunAsync(admin => _userService.RemoveOrDeactivateStaffAsync(target.Id, admin)));
    }

    /// <summary>Pasif hesabı yeniden aktifleştirir (yanlış işlemi geri alma imkânı).</summary>
    [RelayCommand]
    private async Task ReactivateSelectedAsync()
    {
        if (SelectedUser is not { IsActive: false } target)
            return;

        await RunAsync(admin => _userService.ReactivateUserAsync(target.Id, admin));
    }

    /// <summary>Yeni personel formunu kayıt ekranıyla aynı doğrulama kurallarıyla kaydeder.</summary>
    [RelayCommand]
    private async Task AddStaffAsync()
    {
        NewStaffError = string.Empty;
        IsBusy = true;
        try
        {
            var result = await _userService.AddStaffAsync(NewFullName, NewEmail, NewPassword, NewPhone);
            if (!result.IsSuccess)
            {
                NewStaffError = result.Message;
                return;
            }

            NewFullName = string.Empty;
            NewEmail = string.Empty;
            NewPhone = string.Empty;
            NewPassword = string.Empty;
            IsAddStaffOpen = false;

            SelectedRoleFilter = "Tümü";
            await LoadAsync();
            SelectedUser = Users.FirstOrDefault(u => u.Id == result.Data?.Id);
            _showNotification(result.Message, false, true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Yeni personel ekleme penceresini boş formla açar.</summary>
    [RelayCommand]
    private void OpenAddStaff()
    {
        NewFullName = string.Empty;
        NewEmail = string.Empty;
        NewPhone = string.Empty;
        NewPassword = string.Empty;
        NewStaffError = string.Empty;
        IsAddStaffOpen = true;
    }

    /// <summary>Yeni personel penceresini kaydetmeden kapatır (Nielsen: kullanıcı kontrolü ve özgürlüğü).</summary>
    [RelayCommand]
    private void CloseAddStaff()
    {
        IsAddStaffOpen = false;
        NewStaffError = string.Empty;
    }

    private async Task RunAsync(Func<int, Task<ServiceResult>> action)
    {
        var admin = SessionService.Instance.CurrentUser;
        if (admin is null) return;

        IsBusy = true;
        try
        {
            var result = await action(admin.Id);
            if (!result.IsSuccess)
            {
                _showNotification(result.Message, true, false);
                return;
            }

            await LoadAsync();
            _showNotification(result.Message, false, true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
