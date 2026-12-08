using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using BacapGenerator.Common;
using BacapGenerator.Configuration;
using BacapGenerator.Configuration.Exceptions;
using JetBrains.Annotations;
using Microsoft.Extensions.Configuration;

namespace BacapGenerator.Datapacks.Models.Settings;

/// <summary>
/// Represents the configuration, filesystem paths, and domain metadata for a datapack.
/// Supports direct binding from configuration providers.
/// </summary>
public sealed class DatapackSettings
{
    /// <summary>
    /// Gets the filesystem path to the root folder of the datapack.
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("path")]
    public string Path { get; init; } = string.Empty;

    /// <summary>
    /// Gets the primary namespace containing the advancements.
    /// </summary>
    [ConfigurationKeyName("main_namespace")]
    public string MainNamespace { get; init; } = string.Empty;

    /// <summary>
    /// Gets the namespace used for custom rewards, functions, and internal macros.
    /// </summary>
    [ConfigurationKeyName("reward_namespace")]
    public string RewardNamespace { get; init; } = string.Empty;

    /// <summary>
    /// Gets the raw string representation of the datapack type as defined in config.yaml.
    /// </summary>
    [ConfigurationKeyName("type")]
    [PublicAPI]
    public string? RawType { get; init; }

    /// <summary>
    /// Gets the parsed and verified datapack operational type.
    /// </summary>
    public DatapackType DatapackType { get; private set; }

    /// <summary>
    /// Gets the precalculated macro command identifier.
    /// </summary>
    public string MacroCommandName => field ??= $"{RewardNamespace}:advancement_made_macro";

    /// <summary>
    /// Gets the optional identifier of the parent datapack when acting as an override addon.
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("parent_datapack_id")]
    public string? ParentDatapackId { get; init; }

    /// <summary>
    /// Gets the raw configuration dictionary mapping tab folder names to milestone advancement paths.
    /// Used internally because <see cref="ConfigurationBinder"/> only supports primitive, enum, or string dictionary keys.
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("milestone_mc_paths")]
    public Dictionary<string, string>? RawMilestoneMcPaths { get; init; }

    /// <summary>
    /// Gets the mapping of advancement tabs to their milestone advancement Minecraft paths.
    /// </summary>
    [PublicAPI]
    public FrozenDictionary<BacapTab, string> MilestoneMcPaths =>
        field ??= RawMilestoneMcPaths?.ToFrozenDictionary(
                      kvp => BacapTab.FromFolderName(kvp.Key),
                      kvp => kvp.Value)
                  ?? FrozenDictionary<BacapTab, string>.Empty;

    /// <summary>
    /// Gets the reverse mapping of milestone advancement Minecraft paths to their target tabs.
    /// </summary>
    private FrozenDictionary<string, BacapTab> MilestoneTabsByMcPath =>
        field ??= MilestoneMcPaths.ToFrozenDictionary(
            kvp => kvp.Value,
            kvp => kvp.Key,
            StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Attempts to resolve the target <see cref="BacapTab"/> associated with a milestone advancement path.
    /// </summary>
    /// <param name="mcPath">The Minecraft resource path of the advancement.</param>
    /// <param name="tab">When this method returns, contains the target tab if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if <paramref name="mcPath"/> matches a configured milestone; otherwise, <see langword="false"/>.</returns>
    /// <example>
    /// <code>
    /// if (settings.TryGetMilestoneTab("bacaped:bacap/enhanced_adventure_milestone", out var tab))
    /// {
    ///     Console.WriteLine(tab.DisplayName); // "Adventure"
    /// }
    /// </code>
    /// </example>
    [PublicAPI]
    public bool TryGetMilestoneTab(string mcPath, [NotNullWhen(true)] out BacapTab? tab)
    {
        if (!string.IsNullOrWhiteSpace(mcPath))
            return MilestoneTabsByMcPath.TryGetValue(mcPath, out tab);

        tab = null;
        return false;
    }

    /// <summary>
    /// Gets the Minecraft resource path for the advancement legend reward.
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("advancement_legend_mc_path")]
    public string? AdvancementLegendMcPath { get; init; }

    [PublicAPI]
    [ConfigurationKeyName("fanpacks_namespace")]
    public string? FanpacksNamespace { get; init; }

    /// <summary>
    /// Validates the current datapack settings and verifies its integrity.
    /// </summary>
    /// <param name="datapackId">The key identifier of this datapack in the configuration dictionary.</param>
    /// <param name="minecraftData">The registry containing validated Minecraft entity and game data.</param>
    /// <exception cref="DatapackConfigurationException">Thrown when a setting rule is violated.</exception>
    /// <example>
    /// <code>
    /// datapackSettings.Validate("bacaped", minecraftData);
    /// </code>
    /// </example>
    public void Validate(string datapackId)
    {
        if (string.IsNullOrWhiteSpace(Path))
        {
            throw new DatapackConfigurationException(
                datapackId,
                DatapackErrorKind.MissingPath,
                $"Path is not defined for datapack '{datapackId}'.",
                nameof(Path));
        }

        DatapackType = ConfigParser.ParseRequiredEnum<DatapackType>(
            RawType,
            datapackId,
            DatapackErrorKind.InvalidDatapackType,
            missingErrorMessage: $"Missing 'type' property for datapack '{datapackId}'. Expected: reference, addon, compatibility_addon.",
            invalidErrorMessage: $"Invalid datapack type '{RawType}' in '{datapackId}'. Allowed values: reference, addon, compatibility_addon.",
            propertyName: "type");

        if (string.IsNullOrWhiteSpace(MainNamespace))
        {
            throw new DatapackConfigurationException(
                datapackId,
                DatapackErrorKind.MissingNamespace,
                $"Main namespace is missing for datapack '{datapackId}'.",
                "main_namespace");
        }

        if (string.IsNullOrWhiteSpace(RewardNamespace))
        {
            throw new DatapackConfigurationException(
                datapackId,
                DatapackErrorKind.MissingNamespace,
                $"Reward namespace is missing for datapack '{datapackId}'.",
                "reward_namespace");
        }

        if (DatapackType == DatapackType.CompatibilityAddon && string.IsNullOrWhiteSpace(ParentDatapackId))
        {
            throw new DatapackConfigurationException(
                datapackId,
                DatapackErrorKind.MissingParentDatapack,
                $"Compatibility addon '{datapackId}' must specify 'parent_datapack_id'.",
                "parent_datapack_id");
        }
    }
}