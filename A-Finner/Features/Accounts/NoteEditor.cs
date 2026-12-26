using A_Finner.Core.Models;
using A_Finner.Core.Navigation;
using A_Finner.Core.Text;
using A_Finner.DesignSystem;
using Microsoft.Maui.Layouts;

namespace A_Finner.Features.Accounts;

/// <summary>Builds the panel that edits one field of a note.</summary>
internal static class NoteEditor
{
    public static View Build(NavAction field, TransactionKind kind, TransactionNote note,
        IReadOnlyList<string> labels, Action<TransactionNote> save)
    {
        var panel = new VerticalStackLayout { Spacing = Tokens.Space.S };
        switch (field)
        {
            case NavAction.Category:
                var choices = Wrap();
                foreach (var category in Categories.For(kind))
                {
                    var selected = note.Category == category;
                    // Tapping the chosen category again clears it.
                    choices.Add(Glass.Chip(Categories.Name(category), selected,
                        () => save(note with { Category = selected ? null : category })));
                }
                panel.Add(choices);
                break;

            case NavAction.Label:
                var entry = Glass.Input("مثلاً سفر", maxLength: TransactionNote.MaxLabel);
                entry.Text = note.Label ?? "";
                var suggestions = Wrap();
                void Suggest(string? typed)
                {
                    suggestions.Children.Clear();
                    foreach (var label in Labels.Suggest(labels, typed))
                        suggestions.Add(Glass.Chip(label, false, () => entry.Text = label));
                }
                entry.TextChanged += (_, e) => Suggest(e.NewTextValue);
                // Offer every earlier label at first, then filter as the person types.
                Suggest("");
                panel.Add(Glass.Field("برچسب", entry));
                panel.Add(suggestions);
                panel.Add(Glass.Button("ذخیره برچسب", () => save(note with { Label = entry.Text })));
                break;

            default:
                var editor = Glass.Multiline("درباره این تراکنش", TransactionNote.MaxDescription);
                editor.Text = note.Description ?? "";
                panel.Add(Glass.Field("توضیحات", editor));
                panel.Add(Glass.Button("ذخیره توضیحات", () => save(note with { Description = editor.Text })));
                break;
        }
        return Glass.Surface(new ScrollView { Content = panel, MaximumHeightRequest = Tokens.Size.Panel },
            Tokens.Radius.Card, Tokens.Space.M);
    }

    private static FlexLayout Wrap() => new() { Wrap = FlexWrap.Wrap, Direction = FlexDirection.Row };
}
