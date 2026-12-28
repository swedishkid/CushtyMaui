using System.Collections.ObjectModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Gallery.Pages;

public sealed record Contact(string Name, string Email, Color Color)
{
    public string Initials => string.Concat(Name.Split(' ').Take(2).Select(word => word[0]));
}

public partial class ContactsPage : ContentPage
{
    private static readonly string[] First = ["Ada", "Grace", "Alan", "Edsger", "Barbara", "Donald", "Margaret", "Dennis"];
    private static readonly string[] Last = ["Lovelace", "Hopper", "Turing", "Dijkstra", "Liskov", "Knuth", "Hamilton", "Ritchie"];
    private static readonly string[] Colors = ["#512BD4", "#B3261E", "#1F7A3A", "#8A5A00", "#00639B"];
    private readonly ObservableCollection<Contact> _contacts;

    public ContactsPage()
    {
        InitializeComponent();
        _contacts = new(Enumerable.Range(0, 10_000).Select(Make));
        List.ItemsSource = _contacts;
    }

    private static Contact Make(int index)
    {
        string first = First[index % First.Length];
        string last = Last[index / First.Length % Last.Length];
        return new Contact($"{first} {last} {index + 1}", $"{first.ToLowerInvariant()}{index + 1}@example.com",
            Color.FromArgb(Colors[index % Colors.Length]));
    }

    private void OnAdd(object? sender, EventArgs e) =>
        _contacts.Insert(0, new Contact("New Contact", "new@example.com", Color.FromArgb(Colors[0])));

    private void OnSearch(object? sender, TextChangedEventArgs e) => List.ItemsSource = string.IsNullOrWhiteSpace(e.NewTextValue)
        ? _contacts
        : _contacts.Where(contact => contact.Name.Contains(e.NewTextValue, StringComparison.OrdinalIgnoreCase)).ToList();

    private async void OnSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is Contact contact)
        {
            List.SelectedItem = null;
            await Shell.Current.GoToAsync("contact", new Dictionary<string, object> { ["contact"] = contact });
        }
    }
}
