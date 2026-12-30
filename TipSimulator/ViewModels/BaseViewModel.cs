using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
namespace TipSimulator.ViewModels;

public abstract class BaseViewModel : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    { if (EqualityComparer<T>.Default.Equals(field, value)) return false; field = value; Changed(name); return true; }
    private bool busy;
    public bool IsBusy { get => busy; protected set { Set(ref busy, value); Changed(nameof(IsReady)); } }
    public bool IsReady => !IsBusy;
    private string status = "";
    public string Status { get => status; protected set => Set(ref status, value); }
    public async Task Guard(Func<Task> work)
    {
        if (IsBusy) return;
        IsBusy = true;
        try { await work(); }
        catch (Exception ex) { await Alert("Unable to complete", ex.Message); }
        finally { IsBusy = false; }
    }
    public static Page Page => Application.Current!.Windows[0].Page!;
    public static Task Alert(string title, string message) => Page.DisplayAlertAsync(title, message, "OK");
}

public sealed class AsyncCommand(Func<Task> action) : ICommand
{
    private bool running;
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => !running;
    public async void Execute(object? parameter)
    {
        if (running) return;
        running = true; CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        try { await action(); }
        catch (Exception ex) { await BaseViewModel.Alert("Something went wrong", ex.Message); }
        finally { running = false; CanExecuteChanged?.Invoke(this, EventArgs.Empty); }
    }
}
