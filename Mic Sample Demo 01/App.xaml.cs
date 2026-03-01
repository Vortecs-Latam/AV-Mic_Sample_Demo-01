using System;
using Microsoft.Maui;
using Microsoft.Extensions.DependencyInjection;
using Mic_Sample_Demo_01.Pages;

namespace Mic_Sample_Demo_01;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }
    
    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    } 
}