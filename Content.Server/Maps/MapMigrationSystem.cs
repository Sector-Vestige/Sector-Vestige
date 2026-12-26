using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Robust.Shared.ContentPack;
using Robust.Shared.EntitySerialization.Systems;
using Robust.Shared.Map.Events;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Markdown;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Utility;

namespace Content.Server.Maps;

/// <summary>
///     Performs basic map migration operations by listening for engine <see cref="MapLoaderSystem"/> events.
///     SV - This whole file has been edited to suit our needs.
/// </summary>
public sealed partial class MapMigrationSystem : EntitySystem
{
    [Dependency] private IResourceManager _resMan = default!;

    /// <summary>
    ///     SV - Migration sources, read in order: a .yml entry is one file, anything else is a directory of .yml files.
    ///     A later file overrides an earlier one for the same prototype id.
    /// </summary>
    private static readonly ResPath[] MigrationFiles =
    [
        new("/migration.yml"),
        new("/_SV/migrations/"),
    ];

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<BeforeEntityReadEvent>(OnBeforeReadEvent);

#if DEBUG
        var mappings = ReadMigrations();

        // Verify that all of the entries map to valid entity prototypes.
        foreach (var newId in mappings.Values) // SV - Foreach loop though the
        {
            if (!string.IsNullOrEmpty(newId) && newId != "null")
                DebugTools.Assert(ProtoMan.HasIndex<EntityPrototype>(newId), $"{newId} is not an entity prototype.");
        }
#endif
    }

    /// <summary>
    /// SV - Rewritten to handle a handle a list of ResPath's instead of a singular one.
    /// </summary>
    private Dictionary<string, string> ReadMigrations()
    {
        var mappings = new Dictionary<string, string>();

        foreach (var path in GetMigrationFiles())
        {
            if (!_resMan.TryContentFileRead(path, out var stream))
                continue;

            using var reader = new StreamReader(stream, EncodingHelpers.UTF8);
            var document = DataNodeParser.ParseYamlStream(reader).FirstOrDefault();

            if (document?.Root is not MappingDataNode fileMappings)
                continue;

            foreach (var (key, value) in fileMappings)
            {
                if (value is not ValueDataNode valueNode)
                    continue;

                if (mappings.ContainsKey(key))
                    Log.Warning($"Migration for {key} in {path} overrides an earlier migration file.");

                mappings[key] = valueNode.Value;
            }
        }

        return mappings;
    }

    /// <summary>
    /// SV - Expands MigrationFiles into actual files, in a stable order.
    /// </summary>
    private IEnumerable<ResPath> GetMigrationFiles()
    {
        foreach (var entry in MigrationFiles)
        {
            if (entry.Extension == "yml")
            {
                yield return entry;
                continue;
            }

            // ContentFindFiles is recursive and makes no ordering guarantee, so sort for deterministic overrides.
            var files = _resMan.ContentFindFiles(entry)
                .Where(path => path.Extension == "yml")
                .OrderBy(path => path.ToString(), StringComparer.Ordinal);

            foreach (var path in files)
                yield return path;
        }
    }

    /// <summary>
    /// SV - Rewritten to handle the list from ReadMigrations
    /// </summary>
    private void OnBeforeReadEvent(BeforeEntityReadEvent ev)
    {
        foreach (var (key, value) in ReadMigrations())
        {
            if (string.IsNullOrWhiteSpace(value) || value == "null")
                ev.DeletedPrototypes.Add(key);
            else
                ev.RenamedPrototypes.Add(key, value);
        }
    }
}
