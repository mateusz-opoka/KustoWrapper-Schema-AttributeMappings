using KustoWrapper.Schema.AttributeMappings.Models;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using KustoWrapper.Schema.AttributeMappings.Attributes;

namespace KustoWrapper.Schema.AttributeMappings.Tests
{
    [TestFixture]
    public class KustoWrapperCommandGeneratorTests
    {
        [Test]
        public void GenerateTableCreateCommand_OnNull_ShouldThrowException()
        {
            Action act = () => KustoWrapperCommandGenerator.GenerateTableCreateCommand(null);
            Assert.That(act.Invoke, Throws.ArgumentNullException);
        }

        [Test]
        public void GenerateTableCreateCommand_OnSampleKustoTable_ShouldStringCommand()
        {
            var command = KustoWrapperCommandGenerator
                .GenerateTableCreateCommand(Fixture.SampleKustoTable);

            Assert.That(command, Is.EqualTo(".create table SampleItems (timestamp:datetime) "));
        }

        [Test]
        public void GenerateTableCreateCommand_OnSampleKustoTable_OnCustomTableName_ShouldStringCommand()
        {
            var tableInfo = Fixture.SampleKustoTable;
            tableInfo.TableName = "TestCustomTableName";

            var command = KustoWrapperCommandGenerator
                .GenerateTableCreateCommand(tableInfo);

            Assert.That(command, Is.EqualTo(".create table TestCustomTableName (timestamp:datetime) "));
        }

        [Test]
        public void GenerateTableCreateCommand_OnSampleKustoTable_OnCustomTableNameWithSpecialChar_ShouldStringCommand()
        {
            var tableInfo = Fixture.SampleKustoTable;
            tableInfo.TableName = "Test-Custom-Table-Name";

            var command = KustoWrapperCommandGenerator
                .GenerateTableCreateCommand(tableInfo);

            Assert.That(command, Is.EqualTo(".create table ['Test-Custom-Table-Name'] (timestamp:datetime) "));
        }

        [Test]
        public void GenerateTableCreateMergeCommand_OnNull_ShouldThrowException()
        {
            Action act = () => KustoWrapperCommandGenerator.GenerateTableCreateMergeCommand(null);
            Assert.That(act.Invoke, Throws.ArgumentNullException);
        }

        [Test]
        public void GenerateTableCreateMergeCommand_OnSampleKustoTable_ShouldStringCommand()
        {
            var command = KustoWrapperCommandGenerator
                .GenerateTableCreateMergeCommand(Fixture.SampleKustoTable);

            Assert.That(command, Is.EqualTo(".create-merge table SampleItems (timestamp:datetime)"));
        }

        [Test]
        public void GenerateTableCreateMergeCommand_OnSampleKustoTable_OnCustomTableName_ShouldStringCommand()
        {
            var tableInfo = Fixture.SampleKustoTable;
            tableInfo.TableName = "TestCustomTableName";

            var command = KustoWrapperCommandGenerator
                .GenerateTableCreateMergeCommand(tableInfo);

            Assert.That(command, Is.EqualTo(".create-merge table TestCustomTableName (timestamp:datetime)"));
        }

        [Test]
        public void GenerateTableCreateMergeCommand_OnSampleKustoTable_OnCustomTableNameWithSpecialChar_ShouldStringCommand()
        {
            var tableInfo = Fixture.SampleKustoTable;
            tableInfo.TableName = "Test-Custom-Table-Name";

            var command = KustoWrapperCommandGenerator
                .GenerateTableCreateMergeCommand(tableInfo);

            Assert.That(command, Is.EqualTo(".create-merge table ['Test-Custom-Table-Name'] (timestamp:datetime)"));
        }

        [Test]
        public void GenerateTableJsonMappingCreateOrAlterCommand_OnNull_ShouldThrowException()
        {
            Action act = () => KustoWrapperCommandGenerator
                .GenerateTableJsonMappingCreateOrAlterCommand(null, "sampleMapping");

            Assert.That(act.Invoke, Throws.ArgumentNullException);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void GenerateTableJsonMappingCreateOrAlterCommand_OnEmptyMappingName_ShouldThrowException(string mappingName)
        {
            Action act = () => KustoWrapperCommandGenerator
                .GenerateTableJsonMappingCreateOrAlterCommand(Fixture.SampleKustoTable, mappingName);

            Assert.That(act.Invoke, Throws.InstanceOf<ArgumentException>());
        }

        [Test]
        public void GenerateTableJsonMappingCreateOrAlterCommand_OnSampleKustoTable_ShouldReturnCommand()
        {
            var command = KustoWrapperCommandGenerator
                .GenerateTableJsonMappingCreateOrAlterCommand(Fixture.SampleKustoTable, "sampleMapping");

            command = command.ReplaceLineEndings();

            const string expected = """
                                    .create-or-alter table SampleItems ingestion json mapping 'sampleMapping'
                                    ```
                                    [{"Properties":{"Path":"$.Timestamp"},"column":"timestamp","datatype":null}]
                                    ```
                                    with (removeOldestIfRequired=False)
                                    """;

            Assert.That(command, Is.EqualTo(expected.ReplaceLineEndings()));
        }

        [Test]
        public void GenerateTableCommands_FromAnnotatedModel_PreservesColumnNamesAndKustoTypes()
        {
            var schema = KustoTableSchemaBuilder.Build<Fixture.Item>();
            const string columns = "(item_id:guid, quantity:int, payload:dynamic)";

            using (Assert.EnterMultipleScope())
            {
                Assert.That(KustoWrapperCommandGenerator.GenerateTableCreateCommand(schema).TrimEnd(),
                    Is.EqualTo($".create table ['Sample-Items'] {columns}"));
                Assert.That(KustoWrapperCommandGenerator.GenerateTableCreateMergeCommand(schema),
                    Is.EqualTo($".create-merge table ['Sample-Items'] {columns}"));
            }
        }

        [Test]
        public void GenerateJsonMapping_FromAnnotatedModel_UsesClrPropertyNamesForPaths()
        {
            var schema = KustoTableSchemaBuilder.Build<Fixture.Item>();
            var command = KustoWrapperCommandGenerator.GenerateTableJsonMappingCreateOrAlterCommand(schema, "ItemMapping");
            var sections = command.Split("```");

            Assert.That(sections, Has.Length.EqualTo(3));
            Assert.That(sections[0].TrimEnd(),
                Is.EqualTo(".create-or-alter table ['Sample-Items'] ingestion json mapping 'ItemMapping'"));

            using var mapping = JsonDocument.Parse(sections[1]);
            var paths = mapping.RootElement.EnumerateArray().ToDictionary(
                entry => entry.GetProperty("column").GetString(),
                entry => entry.GetProperty("Properties").GetProperty("Path").GetString());

            Assert.That(paths, Is.EquivalentTo(new Dictionary<string, string>
            {
                ["item_id"] = "$.ItemId",
                ["quantity"] = "$.Quantity",
                ["payload"] = "$.Payload"
            }));
        }

        private static class Fixture
        {
            [KustoTable("Sample-Items")]
            public class Item
            {
                [KustoColumn("item_id")] public Guid ItemId { get; set; }
                [KustoColumn("quantity")] public int? Quantity { get; set; }
                [KustoColumn("payload")] public Dictionary<string, string> Payload { get; set; }
            }

            public static KustoTableInfo SampleKustoTable => new()
            {
                TableName = "SampleItems",
                Columns = new Dictionary<string, KustoColumnInfo>
                {
                    {"timestamp", new KustoColumnInfo("timestamp", typeof(DateTime), "Timestamp")}
                }
            };
        }
    }
}
