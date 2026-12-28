using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace Gallery.Pages;

public sealed class ContactPage : ContentPage, IQueryAttributable
{
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        Contact contact = (Contact)query["contact"];
        Title = contact.Name;
        Content = new VerticalStackLayout
        {
            Padding = 24,
            Spacing = 8,
            Children = { new Label { Text = contact.Name, FontSize = 24 }, new Label { Text = contact.Email } },
        };
    }
}
