using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SportClub.Maui.Services;

namespace SportClub.Maui.ViewModels;

/// <summary>
/// Oma profiil (klient ja treener): nime, e-posti ja parooli muutmine.
/// Kõik muudatused kinnitatakse praeguse parooliga; API saadab pärast muutmist e-kirja.
/// </summary>
public partial class ProfileViewModel : BaseViewModel
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");

    private readonly ApiClient _api;
    private readonly AuthState _auth;

    public ProfileViewModel(ApiClient api, AuthState auth)
    {
        _api = api;
        _auth = auth;
    }

    // Nimi ja e-post
    [ObservableProperty] private string fullName = "";
    [ObservableProperty] private string email = "";
    [ObservableProperty] private string profilePassword = "";

    // Parool
    [ObservableProperty] private string currentPassword = "";
    [ObservableProperty] private string newPassword = "";
    [ObservableProperty] private string confirmPassword = "";

    /// <summary>Täidab väljad praeguste andmetega (API-st, et oleks värske).</summary>
    [RelayCommand]
    private Task LoadAsync() => RunAsync(async () =>
    {
        FullName = _auth.User?.Name ?? "";
        Email = _auth.User?.Email ?? "";
        var me = await _api.GetMeAsync();
        FullName = me.Name;
        Email = me.Email;
    });

    [RelayCommand]
    private Task SaveProfileAsync() => RunAsync(async () =>
    {
        // Kliendipoolne kontroll (API kontrollib samu reegleid uuesti)
        var name = FullName.Trim();
        var mail = Email.Trim();
        if (name.Length < 2) { await ToastAsync(Loc.T("profile.v.title"), Loc.T("register.v.name")); return; }
        if (!EmailRegex.IsMatch(mail)) { await ToastAsync(Loc.T("profile.v.title"), Loc.T("login.badEmail")); return; }
        if (name == _auth.User?.Name && string.Equals(mail, _auth.User?.Email, StringComparison.OrdinalIgnoreCase))
        { await ToastAsync(Loc.T("profile.v.title"), Loc.T("profile.v.same")); return; }
        if (string.IsNullOrEmpty(ProfilePassword)) { await ToastAsync(Loc.T("profile.v.title"), Loc.T("profile.v.current")); return; }

        var response = await _api.UpdateProfileAsync(name, mail, ProfilePassword);
        // Uus token (selles on uus nimi ja e-post) ja uued andmed seadmesse.
        await _auth.SignInAsync(response, mail.ToLowerInvariant());
        ProfilePassword = "";
        Email = mail.ToLowerInvariant();
        await ToastAsync(Loc.T("profile.savedTitle"), Loc.T("profile.savedText", Email));
    }, alertOnError: true);

    [RelayCommand]
    private Task ChangePasswordAsync() => RunAsync(async () =>
    {
        if (string.IsNullOrEmpty(CurrentPassword)) { await ToastAsync(Loc.T("profile.v.title"), Loc.T("profile.v.current")); return; }
        if (NewPassword.Length < 8) { await ToastAsync(Loc.T("profile.v.title"), Loc.T("register.v.password")); return; }
        if (NewPassword != ConfirmPassword) { await ToastAsync(Loc.T("profile.v.title"), Loc.T("register.v.confirm")); return; }

        await _api.ChangePasswordAsync(CurrentPassword, NewPassword);
        CurrentPassword = NewPassword = ConfirmPassword = "";
        await ToastAsync(Loc.T("profile.pwTitle"), Loc.T("profile.pwText", _auth.User?.Email));
    }, alertOnError: true);

    /// <summary>Paroolid ei jää mällu, kui lehelt lahkutakse.</summary>
    public void ClearPasswords() => ProfilePassword = CurrentPassword = NewPassword = ConfirmPassword = "";

    [RelayCommand]
    private Task BackAsync() => GoBackAsync();
}
