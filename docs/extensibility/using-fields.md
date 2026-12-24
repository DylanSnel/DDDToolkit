---
title: Declaring and changing fields
---

# Declaring and changing fields

The examples add customizable fields to the work orders of Harbor Works, in the module Works.

## Declaring the classes

The attribute `[Extensible]` gives an aggregate root customizable fields. The argument is the record kind, which is the kind of
record that a field belongs to. For example, `Works.WorkOrder` is the record kind of the work orders.
`[OfTenant]` of Tenancy marks the property that holds the tenant of the work order.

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

The attribute `[SuppliedFields<WorkOrder>]` marks a static class. The `FieldDefinition` values in the class are the supplied
fields of the work orders. [DDD12002](../diagnostics.md#ddd12002) reports a class that the generator cannot read.

A supplied field is a `FieldDefinition` with these parts:

- `FieldKey` is the stable key of the field, such as `description`. The records store their values under the key.
- `FieldType` is the type of the value, such as `LongText`.
- `FieldLabel` holds the label in each language, such as `en` "Description" and `nl` "Omschrijving".
- `Position` sets the place of the field on the form. A field with position 10 comes before a field with position 20.
- `IsFilterable` allows a filter on the field.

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

- The field types are `Text`, `LongText`, `Number`, `Boolean`, `Date` and `Option`. A field of the type `Option` has a list of
  options, such as the disciplines `electrical` and `mechanical`.
- `Source` holds who writes the value. A person changes a `Declared` field. The module changes a `Measured` or an `External`
  field with `ChangeFieldsByModule`.
- Read `IsRequired` in a form of your application to mark an empty field. `ChangeFields` accepts a record without the value.
  `FieldSchema.Missing` returns the required fields without a value, for an application that refuses a next step.

The class for the copies has the attribute `[EntityDefinitionAggregate<TId>]`. One class holds the copies of every record kind
of the module. For example, Harbor Works has one row for the fields of its work orders.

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

## Tables and registration

`AddExtensibility` maps the tables. The argument `scope` names the property that holds the tenant of a copy.

**Works.Infrastructure/WorksContext.cs, the model**

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.HasDefaultSchema("Works");
    modelBuilder.AddExtensibility(Database, scope: copy => copy.TenantId);
}
```

The registrations add `IFieldService`, the current tenant on a new copy, and the DataLoader.

**Works.Infrastructure/WorksInfrastructure.cs, the registrations**

```csharp
services.AddExtensibilityEntityFramework<WorksContext>();
services.AddExtensibilityTenancy<EntityDefinition, EntityDefinitionId, TenantId, SeatId>();
services.AddExtensibilityDataLoaders();
```

- `AddExtensibility` maps the tables `EntityDefinitions` and `FieldDefinitions`, and the column `Fields` in the table of every
  `[Extensible]` class. A migration gives the existing rows the value `{}`.
- Call `configurationBuilder.AddDDDToolkitConventions()` in `ConfigureConventions` of the context.
- Postgres 15 or later is required. Sqlite works for tests. On Sqlite, a filter or a sort order on a `Number`
  field does not work.
- Call `AddExtensibilityTenancy()` without type arguments in a project that declares the class for the copies and sees the
  tenant and seat classes.
- Call `outbox.AddExtensibilityDomainEvents()` in `UseOutbox` when the context has an outbox.
- Pass `scope: null` and leave out `AddExtensibilityTenancy` in an application without tenants.

## Changing the values of a record

A handler takes `IFieldService fields`. `GetSchemaAsync<WorkOrder>` returns the fields of the tenant as a `FieldSchema`.
`FieldInput` holds a new value for one field, such as the text `B1` for the field `berth`.

**Works.Application/WorkOrders/ChangeWorkOrderFields/ChangeWorkOrderFields.cs, the call**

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

**Works.Application/WorkOrders/AddWorkOrderField/AddWorkOrderField.cs, the call**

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
- A module can get a second record kind in a later release, for example `Works.Installation` next to `Works.WorkOrder`. A tenant
  that already has copies has no copy of `Works.Installation`. Until the tenant gets a copy, the tenant has the supplied
  fields of `Works.Installation`. The application calls `CreateCopiesAsync` again for each tenant that has the module for
  customizable fields. The call makes only the missing copy.
- A request can save a value while another request deletes the field. That value stays in the column `Fields`, and
  `FieldSchema.Read` leaves it out. `AddAsync` and `AddOptionAsync` skip a key that a record still has as a value. A new field
  `Berth` then gets the key `berth_2`.
- `IFieldService` cannot change the type or the source of a field. To get another type, the tenant deletes the field with
  `DeleteAsync` and adds a new field. `DeleteAsync` works only when no record has a value for the key.

### Fields of a subtype

A field with a `Subtype` belongs to a part of the records. For example, the field `pressure` belongs to the installations of
the type `pump`. `FieldAddress` names a field with its key and its subtype. Two subtypes can each have a field `pressure`. With
`[Extensible("Works.Installation", KeysAreUniqueAcrossSubtypes = true)]`, the second field gets the key `pressure_2`.

## Filters and sort orders

`WhereFields` takes a list of `FieldFilter` values. For example, `FieldFilter.Contains` keeps the work orders with `B1` in the
field `berth`.

**Works.Infrastructure/WorkOrderReads.cs, the query**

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

Each value in the list `fields` has a GraphQL type that fits the type of the field. For example, the text `B1` of the field
`berth` is a `TextFieldValue`. A number is a `NumberFieldValue`, and the chosen option of a discipline is an
`OptionFieldValue`. Every type has the `key` of the field and the definition in `field`.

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
- Write `IFieldSchemaDataLoader<EntityDefinition, EntityDefinitionId>` as the parameter of a resolver in a class with
  `[ObjectType<T>]`. The generator of HotChocolate cannot read the short name `IFieldSchemaDataLoader`, because another
  generator writes that name.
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
| `Extensibility.Field.Limit-Reached` | The tenant added 100 fields to the record kind. |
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
