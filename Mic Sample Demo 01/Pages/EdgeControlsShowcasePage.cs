using Mic_Sample_Demo_01.Controls;

namespace Mic_Sample_Demo_01.Pages;

public sealed class EdgeControlsShowcasePage : ContentPage
{
    public EdgeControlsShowcasePage()
    {
        Title = "Controls Showcase";

        SetDynamicResource(BackgroundColorProperty, "AvecionPageBackground");

        var title = new Label
        {
            Text = "Avecion Controls",
            FontFamily = "OpenSansSemibold",
            FontSize = 24
        };
        title.SetDynamicResource(Label.TextColorProperty, "AvecionTextPrimary");

        var subtitle = new Label
        {
            Text = "Internal visual smoke test for Sprint 43 shared controls.",
            FontFamily = "OpenSansRegular",
            FontSize = 14
        };
        subtitle.SetDynamicResource(Label.TextColorProperty, "AvecionTextSecondary");

        var textField = new EdgeTextField
        {
            Placeholder = "Email or username",
            Keyboard = Keyboard.Email,
            ReturnType = ReturnType.Next
        };

        var passwordField = new EdgePasswordField
        {
            Placeholder = "Password",
            ReturnType = ReturnType.Done
        };

        var primaryButton = new EdgePrimaryButton
        {
            Text = "Primary action"
        };

        var secondaryButton = new EdgeSecondaryButton
        {
            Text = "Secondary action"
        };

        var providerButton = new EdgeProviderButton
        {
            Text = "Continue with provider"
        };

        var disabledButton = new EdgePrimaryButton
        {
            Text = "Disabled action",
            IsEnabled = false
        };

        var toolbar = new EdgeToolbar
        {
            LeadingText = "‹",
            Title = "Diagnostics",
            Subtitle = "Toolbar smoke test",
            ActionText = "Refresh"
        };

        var card = new EdgeCard
        {
            Content = new VerticalStackLayout
            {
                Spacing = 14,
                Children =
                {
                    new EdgeSectionHeader
                    {
                        Title = "Shared Controls",
                        Subtitle = "Card, toolbar, text fields, primary, secondary, provider and disabled states."
                    },
                    toolbar,
                    textField,
                    passwordField,
                    primaryButton,
                    secondaryButton,
                    providerButton,
                    disabledButton
                }
            }
        };

        Content = new ScrollView
        {
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(20, 24),
                Spacing = 18,
                Children =
                {
                    title,
                    subtitle,
                    card
                }
            }
        };
    }
}
