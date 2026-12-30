using Microsoft.Extensions.DependencyInjection;

namespace TipSimulator;

public partial class App : Application
{
	private readonly Views.TipPage tipPage;
	public App(Views.TipPage tipPage)
	{
		InitializeComponent();
		this.tipPage = tipPage;
		UserAppTheme = AppTheme.Light;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new NavigationPage(tipPage) { BarBackgroundColor = Colors.White, BarTextColor = Color.FromArgb("#333333") });
	}
}
