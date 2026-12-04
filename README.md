[![NuGet](https://img.shields.io/nuget/v/KustoWrapper.Schema.AttributeMappings)](https://www.nuget.org/packages/KustoWrapper.Schema.AttributeMappings/)
[![build](https://github.com/mateusz-opoka/KustoWrapper-Schema-AttributeMappings/actions/workflows/main.yml/badge.svg?branch=master)](https://github.com/mateusz-opoka/KustoWrapper-Schema-AttributeMappings/actions/workflows/main.yml)
[![codecov](https://codecov.io/gh/mateusz-opoka/KustoWrapper-Schema-AttributeMappings/branch/master/graph/badge.svg)](https://codecov.io/gh/mateusz-opoka/KustoWrapper-Schema-AttributeMappings)
[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](https://github.com/mateusz-opoka/KustoWrapper-Schema-AttributeMappings/blob/master/LICENSE)

# KustoWrapper.Schema.AttributeMappings

Generate Azure Data Explorer table schemas and JSON ingestion mappings from attributes on C# models. The library produces management command strings that you can run in your target database using a Kusto client with management permissions.

## Installation

```sh
dotnet add package KustoWrapper.Schema.AttributeMappings
```

The NuGet package targets .NET Standard 2.0 and uses `Microsoft.Azure.Kusto.Data` to format commands.

## Example

```csharp
using System;
using KustoWrapper.Schema.AttributeMappings;
using KustoWrapper.Schema.AttributeMappings.Attributes;

var schema = KustoTableSchemaBuilder.Build<Item>();
var create = KustoWrapperCommandGenerator.GenerateTableCreateCommand(schema);
var createMerge = KustoWrapperCommandGenerator.GenerateTableCreateMergeCommand(schema);
var jsonMapping = KustoWrapperCommandGenerator
    .GenerateTableJsonMappingCreateOrAlterCommand(schema, "ItemsMapping");

[KustoTable("Items")]
public class Item
{
    [KustoColumn("item_id")]
    public Guid ItemId { get; set; }

    [KustoColumn("recorded_at")]
    public DateTime RecordedAt { get; set; }

    [KustoColumn]
    public int? Quantity { get; set; }
}
```

Run the `.create table` command for a new table or `.create-merge table` to add missing columns to an existing table. Then run the JSON mapping command and reference `ItemsMapping` when ingesting JSON into `Items`. This model expects input such as:

```json
{"ItemId":"f9dcf11f-749f-4e16-bd5a-44823ba60b50","RecordedAt":"2026-01-15T12:00:00Z","Quantity":3}
```

## Mapping rules

- Omitting `[KustoTable]` uses the CLR type name. Use `Build(typeof(Item))` when the model type is known only at runtime.
- The builder includes public properties marked with `[KustoColumn]`. Omitting the column name uses the CLR property name. Duplicate column names throw `InvalidOperationException`.
- JSON paths use CLR property names and casing. For example, `[KustoColumn("item_id")]` on `ItemId` maps `$.ItemId` to `item_id`. If your serializer emits `itemId` or uses a JSON naming attribute, align the payload or adjust the generated mapping before running it.

| C# type | Kusto type |
| --- | --- |
| `bool` | `bool` |
| `DateTime` | `datetime` |
| `Guid` | `guid` |
| `int` | `int` |
| `long` | `long` |
| `double` | `real` |
| `decimal` | `decimal` |
| `string` | `string` |
| `TimeSpan` | `timespan` |
| `object`, collections, and other CLR types | `dynamic` |

Nullable value types use the same Kusto type as their underlying CLR type.

## Running tests

Install the .NET 11 SDK and run:

```sh
dotnet test src/KustoWrapper.Schema.AttributeMappings.sln --configuration Release
```

Tests run locally without an Azure Data Explorer cluster.
