using KustoWrapper.Schema.AttributeMappings.Attributes;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace KustoWrapper.Schema.AttributeMappings.Tests
{
    [TestFixture]
    public class KustoTableSchemaBuilderTests
    {
        [Test]
        public void Build_OnNull_Should_ThrowException()
        {
            Action act = () => KustoTableSchemaBuilder.Build(null);
            Assert.That(act.Invoke, Throws.ArgumentNullException);
        }

        [TestCase(typeof(Fixture.StructBasedPropertiesClass<bool>), typeof(bool))]
        [TestCase(typeof(Fixture.StructBasedPropertiesClass<DateTime>), typeof(DateTime))]
        [TestCase(typeof(Fixture.StructBasedPropertiesClass<Guid>), typeof(Guid))]
        [TestCase(typeof(Fixture.StructBasedPropertiesClass<int>), typeof(int))]
        [TestCase(typeof(Fixture.StructBasedPropertiesClass<long>), typeof(long))]
        [TestCase(typeof(Fixture.StructBasedPropertiesClass<double>), typeof(double))]
        [TestCase(typeof(Fixture.StructBasedPropertiesClass<TimeSpan>), typeof(TimeSpan))]
        [TestCase(typeof(Fixture.StructBasedPropertiesClass<decimal>), typeof(decimal))]
        public void Build_OnStructBasedProperties_Should_BuildDescription(Type classWithProperies, Type expectedPropertyType)
        {
            var act = KustoTableSchemaBuilder.Build(classWithProperies);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(act.Columns["property"].Name, Is.EqualTo("property"));
                Assert.That(act.Columns["property"].Type, Is.EqualTo(expectedPropertyType));
                Assert.That(act.Columns["property"].SourcePropertyName, Is.EqualTo(nameof(Fixture.StructBasedPropertiesClass<bool>.Property)));
                Assert.That(act.Columns["nullable_property"].Name, Is.EqualTo("nullable_property"));
                Assert.That(act.Columns["nullable_property"].Type, Is.EqualTo(expectedPropertyType));
                Assert.That(act.Columns["nullable_property"].SourcePropertyName, Is.EqualTo(nameof(Fixture.StructBasedPropertiesClass<bool>.NullableProperty)));
            }
        }

        [TestCase(typeof(Fixture.ClassBasedPropertiesClass<object>), typeof(object))]
        [TestCase(typeof(Fixture.ClassBasedPropertiesClass<string>), typeof(string))]
        [TestCase(typeof(Fixture.ClassBasedPropertiesClass<int[]>), typeof(object))]
        [TestCase(typeof(Fixture.ClassBasedPropertiesClass<List<int>>), typeof(object))]
        [TestCase(typeof(Fixture.ClassBasedPropertiesClass<Dictionary<int, int>>), typeof(object))]
        [TestCase(typeof(Fixture.ClassBasedPropertiesClass<HashSet<int>>), typeof(object))]
        [TestCase(typeof(Fixture.ClassBasedPropertiesClass<Fixture.CustomType>), typeof(object))]
        public void Build_OnClassBasedProperties_Should_BuildDescription(Type classWithProperies, Type expectedPropertyType)
        {
            var act = KustoTableSchemaBuilder.Build(classWithProperies);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(act.Columns["property"].Name, Is.EqualTo("property"));
                Assert.That(act.Columns["property"].SourcePropertyName, Is.EqualTo(nameof(Fixture.ClassBasedPropertiesClass<object>.Property)));
                Assert.That(act.Columns["property"].Type, Is.EqualTo(expectedPropertyType));
            }
        }

        [Test]
        public void Build_OnUnnamedKustoColumn_Should_ReturnPropertyName()
        {
            var act = KustoTableSchemaBuilder.Build<Fixture.UnnamedKustoColumn>();
            Assert.That(act.Columns, Does.ContainKey(nameof(Fixture.UnnamedKustoColumn.Property)));
        }

        [Test]
        public void Build_OnDuplicatedColumName_Should_ThrowException()
        {
            Action act = () => KustoTableSchemaBuilder.Build<Fixture.DuplicatedNameKustoColum>();

            Assert.That(act.Invoke, Throws.InvalidOperationException
                .With.Message.EqualTo("Column name `column` already exist."));
        }

        [Test]
        public void Build_OnUnnamedKustoTable_Should_ReturnClassName()
        {
            var act = KustoTableSchemaBuilder.Build<Fixture.UnnamedKustoTable>();
            Assert.That(act.TableName, Is.EqualTo(nameof(Fixture.UnnamedKustoTable)));
        }

        [Test]
        public void Build_NamedKustoTable_Should_ReturnNameFromAttribute()
        {
            var act = KustoTableSchemaBuilder.Build<Fixture.NamedKustoTable>();
            Assert.That(act.TableName, Is.EqualTo("named_kusto_table"));
        }

        [Test]
        public void Build_UsesModelNameAndIncludesOnlyAnnotatedPublicProperties()
        {
            var schema = KustoTableSchemaBuilder.Build<Fixture.PartiallyMappedTable>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(schema.TableName, Is.EqualTo(nameof(Fixture.PartiallyMappedTable)));
                Assert.That(schema.Columns.Keys, Is.EquivalentTo(new[] { "included" }));
                Assert.That(schema.Columns["included"].SourcePropertyName,
                    Is.EqualTo(nameof(Fixture.PartiallyMappedTable.Included)));
            }
        }

        private static class Fixture
        {
            public abstract class StructBasedPropertiesClass<T> where T : struct
            {
                [KustoColumn("property")] public T Property => default;
                [KustoColumn("nullable_property")] public T? NullableProperty => default;
            }

            public abstract class ClassBasedPropertiesClass<T> where T : class
            {
                [KustoColumn("property")] public T Property => default;
            }

            public abstract class UnnamedKustoColumn
            {
                [KustoColumn] public int Property => default;
            }

            [SuppressMessage("ReSharper", "UnusedMember.Local")]
            public abstract class DuplicatedNameKustoColum
            {
                [KustoColumn("column")] public object Property1 => default;
                [KustoColumn("column")] public object Property2 => default;
            }

            public abstract class CustomType { }

            public abstract class UnnamedKustoTable { }

            [KustoTable("named_kusto_table")]
            public abstract class NamedKustoTable { }

            [KustoTable(null)]
            public class PartiallyMappedTable
            {
                [KustoColumn("included")] public string Included => string.Empty;
                public int Ignored => 0;
                [KustoColumn("private")] private int Private => 0;
            }
        }
    }
}
