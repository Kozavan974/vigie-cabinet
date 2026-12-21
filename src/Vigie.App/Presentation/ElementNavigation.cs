using System.ComponentModel;
using System.Runtime.CompilerServices;
using Vigie.Texts;

namespace Vigie.App.Presentation;

public sealed class ElementNavigation : INotifyPropertyChanged
{
    private bool _estSelectionne;

    public ElementNavigation(RubriqueId id, string cleLibelle)
    {
        Id = id;
        Libelle = Textes.Lire(cleLibelle);
    }

    public RubriqueId Id { get; }

    public string Libelle { get; }

    public bool EstSelectionne
    {
        get => _estSelectionne;
        set
        {
            if (_estSelectionne == value)
            {
                return;
            }

            _estSelectionne = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? nom = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
