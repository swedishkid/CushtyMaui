using Microsoft.Maui;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Gallery.Pages;

/// <summary>MAUI's animations and gestures: the square turns on a click and is dragged by the pointer.</summary>
public sealed class MotionPage : ContentPage
{
    public MotionPage()
    {
        Title = "Motion";
        BoxView square = new() { Color = Color.FromArgb("#D9375C"), CornerRadius = 16, WidthRequest = 120, HeightRequest = 120 };
        Label place = new() { Text = "Drag the square", HorizontalOptions = LayoutOptions.Center };
        PanGestureRecognizer pan = new();
        double x = 0, y = 0;
        pan.PanUpdated += (_, e) =>
        {
            switch (e.StatusType)
            {
                case GestureStatus.Started:
                    (x, y) = (square.TranslationX, square.TranslationY);
                    break;
                case GestureStatus.Running:
                    (square.TranslationX, square.TranslationY) = (x + e.TotalX, y + e.TotalY);
                    place.Text = $"{square.TranslationX:F0}, {square.TranslationY:F0}";
                    break;
            }
        };
        square.GestureRecognizers.Add(pan);
        Button turn = new() { Text = "Turn", HorizontalOptions = LayoutOptions.Center };
        turn.Clicked += async (_, _) =>
        {
            await Task.WhenAll(square.RotateToAsync(360, 600, Easing.CubicInOut), square.ScaleToAsync(1.3, 300));
            square.Rotation = 0;
            await square.ScaleToAsync(1, 300, Easing.SpringOut);
        };
        Content = new VerticalStackLayout
        {
            Spacing = 32,
            VerticalOptions = LayoutOptions.Center,
            Children = { square, place, turn },
        };
    }
}
