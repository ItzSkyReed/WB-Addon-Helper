using Core.DataComponents.Components;
using Core.Items;
using Core.Registries;
using Core.TextComponents.Components;
using Core.Utils;
using Spectre.Console;
using UI.Styling;

namespace UI.Actions.Common.Components.Wizards;

/// <summary>
/// Wizard for configuring and formatting multiple lines of lore on an item stack (<c>minecraft:lore</c>).
/// Includes smart word-wrapping with Unicode visual cell-width calculation.
/// </summary>
public class LoreWizard : IComponentWizard
{
    private static readonly string AutoWrapAction = $"+ Add Text (Auto-wrap to {LoreTextWrapper.DefaultMaxLineWidth} cols)";

    /// <inheritdoc/>
    public string ComponentId => LoreComponent.ComponentId;

    /// <inheritdoc/>
    public string DisplayTitle => "Lore Tooltip (minecraft:lore)";

    /// <inheritdoc/>
    public void Execute(ItemStack stack, MinecraftData mcData)
    {
        var existing = stack.Components.Get<LoreComponent>();
        var lines = existing?.Lines.Select(l => (l as PlainTextComponent)?.Text ?? l.ToString()!).ToList() ?? [];

        while (true)
        {
            TuiTheme.RenderHeader("Lore Configuration");

            if (lines.Count == 0)
                AnsiConsole.MarkupLine("[Gray84]No lore lines configured.[/]\n");
            else
            {
                for (var i = 0; i < lines.Count; i++)
                {
                    var width = LoreTextWrapper.MeasureVisualWidth(lines[i]);
                    AnsiConsole.MarkupLine($"[Gray84]{i + 1,2}:[/] [italic purple]{Markup.Escape(lines[i])}[/] [grey]({width} cols)[/]");
                }
                AnsiConsole.WriteLine();
            }

            var prompt = new SelectionPrompt<string>().Title("Choose an action:");
            if (LoreTextWrapper.UsesManualWrapping(stack))
                prompt.AddChoices(AutoWrapAction);

            var action = AnsiConsole.Prompt(prompt.AddChoices(
                "+ Add Single Line (Raw)",
                "- Remove Last Line",
                "[red]Clear All[/]",
                "Done (Save)"));

            switch (action)
            {
                case var _ when action == AutoWrapAction:
                    var rawText = AnsiConsole.Prompt(
                        new TextPrompt<string>("Enter text to wrap (supports long paragraphs):")
                    );

                    var wrapped = LoreTextWrapper.WrapText(rawText);
                    lines.AddRange(wrapped);
                    TuiTheme.ShowSuccess($"Added {wrapped.Count} wrapped line(s).");
                    break;

                case "+ Add Single Line (Raw)":
                    var newLine = AnsiConsole.Prompt(new TextPrompt<string>("Enter literal line:"));
                    lines.Add(newLine);
                    break;

                case "- Remove Last Line":
                    if (lines.Count > 0)
                        lines.RemoveAt(lines.Count - 1);
                    break;

                case "[red]Clear All[/]":
                    lines.Clear();
                    break;

                case "Done (Save)":
                    if (lines.Count == 0)
                    {
                        stack.Components.Remove<LoreComponent>();
                        TuiTheme.ShowSuccess("Lore cleared.");
                    }
                    else
                    {
                        stack.Components.Set(new LoreComponent([.. lines]));
                        TuiTheme.ShowSuccess($"Saved {lines.Count} lore lines.");
                    }
                    TuiTheme.WaitForKey();
                    return;
            }
        }
    }
}