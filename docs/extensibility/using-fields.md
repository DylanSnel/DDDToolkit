---
title: Declaring and changing fields
---

# Declaring and changing fields

The examples add customizable fields to the work orders of Harbor Works, in the module Works.

## Declaring the classes

**Works.Domain/WorkOrder.cs**

```csharp
[AggregateRoot<Guid>]
[Extensible("Works.WorkOrder")]
public sealed partial class WorkOrder
{
    [OfTenant]
    public TenantId TenantId { get; private set; }
}
```

- `Works.WorkOrder` is the name of the record kind. The name is the module and the kind, joined by a period. The copies store
  the name, so keep the name when the class gets another name.
- The generator writes the static property `RecordKind`, the property `Fields`, and the methods `ChangeFields` and
  `ChangeFieldsByModule`.
- [DDD12001](../diagnostics.md#ddd12001) reports a class that cannot take these members.

**Works.Domain/WorkOrderFields.cs**

```csharp
[SuppliedFields<WorkOrder>]
public static class WorkOrderFields
{
    public static readonly FieldDefinition Description =
        new(FieldKey.Create("description"), FieldType.LongText, new FieldLabel([new("en", "Description"), new("nl", "Omschrijving")]))
        {
            Position = 10,
            IsFilterable = true,
        };
}
```

- The field types are `Text`, `LongText`, `Number`, `Boolean`, `Date` and `Option`.
- `Source` holds who writes the value. A person changes a `Declared` field. The module changes a `Measured` or an `External`
  field with `ChangeFieldsByModule`.
- A form marks an empty field that has `IsRequired`. A save accepts a record without the value. `FieldSchema.Missing` returns the
  required fields without a value, for an application that refuses a next step.

**Works.Domain/EntityDefinition.cs**

```csharp
[EntityId<Guid>]
public readonly partial record struct EntityDefinitionId;

[EntityDefinitionAggregate<EntityDefinitionId>]
public sealed partial class EntityDefinition
{
    [OfTenant]
    public TenantId TenantId { get; private set; }
}
```

One class holds the copies of every record kind of the module.

## Tables and registration

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.HasDefaultSchema("Works");
    modelBuilder.AddExtensibility(Database, scope: copy => copy.TenantId);
}
```

```csharp
services.AddExtensibilityEntityFramework<WorksContext>();
services.AddExtensibilityTenancy<EntityDefinition, EntityDefinitionId, TenantId, SeatId>();
services.AddExtensibilityDataLoaders();
```

- `AddExtensibility` maps the tables `EntityDefinitions` and `FieldDefinitions`, and the column `Fields` in the table of every
  `[Extensible]` class. A migration gives the existing rows the value `{}`.
- The context calls `configurationBuilder.AddDDDToolkitConventions()`.
- Postgres 15 or later is required. Sqlite works for tests. On Sqlite, a filter or a sort order on a `Number`
  field does not work.
- A project that declares the class for the copies and sees the tenant and seat classes calls `AddExtensibilityTenancy()`
  without type arguments.
- An outbox registers the events with `outbox.AddExtensibilityDomainEvents()`.
- An application without tenants passes `scope: null` and leaves out `AddExtensibilityTenancy`.

## Changing the values of a record

```csharp
var schema = await fields.GetSchemaAsync<WorkOrder>(cancellationToken);
var changed = workOrder.ChangeFields(schema, [FieldInput.Text(FieldKey.Create("berth"), "B1")]);
```

- `ChangeFields` returns an error for an unknown field, a value of another type or an unknown option.
- A field that the call does not name keeps its value. `FieldInput.Empty(key)` clears a field.
- `schema.Read(workOrder.Fields)` returns the values with their definitions, in the order of the form.
- `FieldValuesChanged` holds the keys of the changed fields. The event holds no values, because a field can hold personal data.
- Your class can refuse a change in the partial method `OnChangingFields(FieldValues changed, ref Error? error)`.

## Changing the fields of a tenant

`IFieldService` changes the copy of the current tenant. Without a copy, each change returns
`Extensibility.Fields.NotCustomizable`.

```csharp
await fields.CreateCopiesAsync(cancellationToken);
var berth = await fields.AddAsync<WorkOrder>(new FieldLabel([new("en", "Berth")]), FieldType.Text, cancellationToken);
```

| Method | What it does |
|---|---|
| `CreateCopiesAsync` | Makes the copy of every record kind of the module. A second call keeps the existing copies. |
| `AddAsync` | Adds a field. The key comes from the label, so `Berth` gets the key `berth`. |
| `RenameAsync`, `MoveAsync`, `SetRequiredAsync`, `SetFilterableAsync` | Change a field. The key stays the same. |
| `RemoveAsync`, `RestoreAsync` | Hide a field and show it again. The records keep their values. |
| `DeleteAsync` | Deletes a field that the tenant added, when no record has a value for the key. |
| `AddOptionAsync`, `RenameOptionAsync`, `MoveOptionAsync`, `DeleteOptionAsync` | Change the options of a field. |

- A tenant adds at most 100 fields to a record kind.
- The type and the source of a field do not change. The tenant deletes the field and adds a new one.

### Fields of a subtype

A field with a `Subtype` belongs to a part of the records. For example, the field `pressure` belongs to the installations of
the type `pump`. `FieldAddress` names a field with its key and its subtype. Two subtypes can each have a field `pressure`. With
`[Extensible("Works.Installation", KeysAreUniqueAcrossSubtypes = true)]`, the second field gets the key `pressure_2`.

## Filters and sort orders

```csharp
var found = context.WorkOrders.WhereFields(schema, [FieldFilter.Contains(FieldKey.Create("berth"), "B1")]);
if (found.IsFailure)
{
    return found.Error;
}

var sorted = found.Value.OrderByField(schema, FieldKey.Create("berth"));
```

- The filters are `Contains`, `Is`, `AtLeast`, `AtMost`, `AnyOf`, `Empty` and `Filled`.
- A filter works on a field with `IsFilterable`.
- Records without a value come last in both directions. An option sorts on its place in the list of the field.

## GraphQL

`AddExtensibilityTypes()` adds the types to a schema. The package adds no query and no mutation.

```graphql
query {
  workOrders {
    fields {
      key
      field { label(language: "nl") type }
      ... on TextFieldValue { text }
      ... on NumberFieldValue { number }
      ... on OptionFieldValue { option { key label(language: "nl") } }
    }
  }
}
```

- The resolver of `fields` reads the schema with `IFieldSchemaDataLoader`, so one query reads the fields
  for a list of records.
- `FieldValueInput` and `FieldFilterInput` are the inputs. `inputs.ToInputs()` gives the inputs of `ChangeFields`, and
  `filters.ToFilters()` gives the filters of `WhereFields`.

## Errors

| Code | When |
|---|---|
| `Extensibility.Fields.NotCustomizable` | The tenant has no copy. |
| `Extensibility.Field.Unknown` | The key is no field, or the tenant removed the field. |
| `Extensibility.Field.Subtype-Mismatch` | The field belongs to another subtype. |
| `Extensibility.Field.Subtype-Invalid` | The key of the subtype has more than 100 characters. |
| `Extensibility.Field.HasValues` | A record has a value, so the field cannot be deleted. |
| `Extensibility.Field.Supplied` | The application supplies the field, so the field cannot be deleted. |
| `Extensibility.Field.Limit-Reached` | The tenant has 100 fields of its own on the record kind. |
| `Extensibility.Field.NoOptions` | The field has another type than `Option`. |
| `Extensibility.Option.InUse` | A record has the option as its value. |
| `Extensibility.Option.Limit-Reached` | The field has 200 options. |
| `Extensibility.Value.Type-Mismatch` | The value has another type than the field. |
| `Extensibility.Value.TooLong` | The text has more than 500 characters, or more than 10,000 for a long text. |
| `Extensibility.Value.Option-Unknown` | The field does not have the option. |
| `Extensibility.Value.NotEditable` | A person changes a measured or an external field. |
| `Extensibility.Value.TooMany` | A GraphQL input has two values. |
| `Extensibility.Filter.NotFilterable` | The field has no `IsFilterable`. |
| `Extensibility.Filter.Operator-Mismatch` | The operator does not work on the type of the field. |
| `Extensibility.Filter.Value-Mismatch` | A GraphQL filter misses the value of its operator, or has another value. |
