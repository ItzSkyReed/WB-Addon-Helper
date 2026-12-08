using BacapGenerator.Advancements.Models;
using BacapGenerator.Common;
using BacapGenerator.Datapacks.Models;
using Core.Commands.Impl;
using Core.Commands.Models;
using Core.McFunctions.Models;
using Core.McFunctions.Models.Extensions;
using Core.TextComponents.Components;
using Core.TextComponents.Events;
using Core.TextComponents.Models;
using JetBrains.Annotations;

namespace BacapGenerator.Advancements.Functions;

/// <summary>
/// Represents the message function file that executes the /tellraw announcement.
/// Preserves any custom commands (e.g., titles, sounds, particles) added by users.
/// </summary>
public sealed class MsgFunction : BaseFunction
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MsgFunction"/> class.
    /// </summary>
    /// <param name="file">The physical file information.</param>
    /// <param name="parsedFunction">The parsed McFunction AST data.</param>
    /// <param name="bacapAdvancement">The BACAP advancement model associated with this function.</param>
    internal MsgFunction(FileInfo file, McFunction parsedFunction, BacapAdvancement bacapAdvancement)
        : base(file, parsedFunction, bacapAdvancement)
    {
    }

    /// <summary>
    /// Generates or updates the tellraw announcement message.
    /// Identifies the existing announcement by looking for standard BACAP placeholders
    /// to preserve other custom commands in the file.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when the required tier is missing in the configuration.</exception>
    /// <summary>
    /// Generates or updates the tellraw announcement message.
    /// Identifies the existing announcement by looking for standard BACAP placeholders
    /// to preserve other custom commands in the file.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the advancement tier is not supported.</exception>
    [PublicAPI]
    public override void Update()
    {
        var entry = BacapAdvancement.Tier.GetDefaultMessage();

        BacapTab? targetTab = null;
        if (entry.TranslationKey.Contains("%5$s", StringComparison.OrdinalIgnoreCase))
        {
            targetTab = BacapAdvancement.Datapack.Settings.TryGetMilestoneTab(BacapAdvancement.McPath, out var milestoneTab)
                ? milestoneTab
                : BacapAdvancement.Tab;
        }

        var newCommand = CreateMessage(
            rootTranslationKey: entry.TranslationKey,
            advancementTitle: BacapAdvancement.TitleText,
            titleColor: entry.TitleColor,
            advancementDesc: BacapAdvancement.CleanDescriptionText,
            descColor: entry.DescriptionColor,
            tab: BacapAdvancement.Tab,
            targetTab: targetTab
        );

        var newLine = newCommand.ToLine();

        var existingIndex = Function.Lines.FindIndex(line =>
        {
            if (line is not ExecutableLine { Command: TellrawCommand tellCmd })
                return false;

            if (tellCmd.Target != Selector.AllPlayers)
                return false;

            return tellCmd.Message is TranslatableComponent trans &&
                   trans.Translate.Contains("%1$s", StringComparison.OrdinalIgnoreCase);
        });

        if (existingIndex >= 0)
            Function.Lines[existingIndex] = newLine;
        else
            Function.Lines.Insert(0, newLine);
    }

    /// <summary>
    /// Builds the <see cref="TellrawCommand"/> announcement for an advancement.
    /// </summary>
    /// <param name="rootTranslationKey">The root translation key containing format placeholders.</param>
    /// <param name="advancementTitle">The title or translation key of the advancement.</param>
    /// <param name="titleColor">The color applied to the advancement title and brackets.</param>
    /// <param name="advancementDesc">The cleaned description text for the hover tooltip.</param>
    /// <param name="descColor">The color applied to the hover description.</param>
    /// <param name="tab">The tab in which the advancement resides (shown in the hover tooltip).</param>
    /// <param name="targetTab">Optional target tab inserted as <c>%2$s</c> for milestone and legend messages.</param>
    /// <returns>A configured <see cref="TellrawCommand"/> targeting all players.</returns>
    private static TellrawCommand CreateMessage(
        string rootTranslationKey,
        string advancementTitle,
        string titleColor,
        string advancementDesc,
        string descColor,
        BacapTab tab,
        BacapTab? targetTab = null)
    {
        var hoverText = new TranslatableComponent(
            Translate: advancementTitle,
            Style: new TextStyle(Color: titleColor),
            Extra:
            [
                new PlainTextComponent("\n"),
                new TranslatableComponent(advancementDesc, Style: new TextStyle(Color: descColor)),
                new PlainTextComponent("\n\n"),
                new TranslatableComponent(
                    Translate: "%1$s tab",
                    Style: new TextStyle(Color: "gray", Italic: true),
                    With: [new TranslatableComponent(tab.DisplayName)]
                )
            ]
        );

        var advancementComponent = new TranslatableComponent(
            Translate: advancementTitle,
            Style: new TextStyle(
                Color: titleColor,
                HoverEvent: new ShowTextHoverEvent(hoverText)
            )
        );

        List<TextComponent> withArgs = [new SelectorComponent(Selector.SelectedPlayer)];

        if (targetTab is not null)
            withArgs.Add(new TranslatableComponent(targetTab.DisplayName));

        withArgs.Add(new PlainTextComponent("[", Style: new TextStyle(Color: titleColor)));
        withArgs.Add(advancementComponent);
        withArgs.Add(new PlainTextComponent("]", Style: new TextStyle(Color: titleColor)));

        var rootMessage = new TranslatableComponent(
            Translate: rootTranslationKey,
            With: withArgs
        );

        return new TellrawCommand(Target: Selector.AllPlayers, Message: rootMessage);
    }
}