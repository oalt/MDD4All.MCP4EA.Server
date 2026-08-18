# MCP4EA server instructions

These notes cover Enterprise Architect (EA) modeling conventions and server-specific quirks that are not
obvious from the individual tool descriptions. Read this once per session before making non-trivial model
changes.

## The Enterprise Architect repository
The Enterprise Architect stores all data in an SQL database, called Repository.
In the Repository all data about elements, packages, connectors, diagrams and additional information is stored.

The Repository is organized as a tree structure - similar to a file system.
UML Packages are used to structure the repository contents and can contain other packages, elements and diagrams.

Also elements can contain diagrams or other elements as children - but no packages.

The root packages in the repository are special packages, because it is not allowed to create elements or diagrams as a child.
Only another package can be created as a child of a root package. A root package is called a "Model" in EA's documentation.

It is not allowed to delete all model/root-packages. At least one model shall always stay.

So it is necessary to add at least one child-package to a model-package to start modeling with elements and diagrams!

## The Type property
- Enterprise Architect does not store different UML element or connector types with different object types. Instead a *Type* property is used to
  set the type of an element, connector or diagram.
- Because of the type mechanism an element can be converted to any other element type just by setting a different type.
- The correct diagram type for a class diagram is 'Logical' - not 'Class'!

## Model vs. view separation

EA keeps the model (packages, elements, connectors) separate from diagrams. Diagrams only hold *references* to
model objects, so:

- Creating an element does **not** put it on any diagram. Call `add_element_to_diagram` explicitly afterwards
  if it should be visible.
- A connector does not need this step: if it still exists between two elements and both of those elements are
  placed on a diagram, the connector automatically appears on that diagram too, whether or not a DiagramLink
  exists for it. A DiagramLink only becomes necessary if the connector should render differently from its
  default style/routing — it stores that layout, shaping and formatting information.
- `remove_element_from_diagram` only removes the reference from that diagram; the element still exists in the
  model. Use `delete_element` to actually delete it.
- The same element/connector can appear on zero, one, or many diagrams.

## Write calls must be sequential

The EA COM session is not safe for concurrent access. Never issue multiple mcp4ea write calls
(create/update/delete on packages, elements, diagrams, connectors) in parallel/batched in one turn — issue them
one at a time. Parallel calls have caused `RPC_E_SERVERFAULT` failures that persist even on retry; if that
happens, call `open_project` again to reset the session before continuing.

## Connectors
- A Connector can be used to connect exactly one source and one target element.
- It is possible to set the source and the target to the same element.
- In the Enterprise Architect the source element is also called the *client* and the target is called the *supplier* element.
- The connected elements are set using an ID reference to source (ClientID) and target (SupplierID).

### Aggregation and Composition

EA has no separate connector type for Composition — only `"Aggregation"` exists as a `Connector.Type`. Whether
it renders as a hollow diamond (Aggregation) or filled diamond (Composition) is controlled by the *end marker*,
not the type. To create either:

1. `create_connector(type: "Aggregation", ...)` with the contained/part element as source and the
   containing/whole element as target (the diamond draws at the target end).
2. `update_connector_end(end: "Target", aggregation: 1)` for a hollow diamond (shared Aggregation), or
   `aggregation: 2` for a filled diamond (Composition).

Do not rely on `create_connector`'s `type` parameter alone to produce a diamond marker.

## Diagrams
- The coordinate system of an EA diagram is mathematical/Cartesian, not screen-style: the origin (0/0) sits at
  the top-left of the visible canvas, x grows to the right (x >= 0), but y grows *upward*, so anything visible
  below the origin has a *negative* y (y <= 0).
- Diagrams show a selection of elements. The layout of the elements and the connectors is stored in *DiagramObject* and *DiagramLink* data.
- The elements on a diagram have a Z-order, represented by a number in the *Sequence* property. The highest number is the top most element.
- Connectors are layouted using the *Path* property of the DiagramLink. The line is bent at these path points.

## Modeling instances
- Some elements can be instances of a type (e.g. a class). To set the instance, the ID of the classifier element must be set to the ClassifierID of the instance element.
- A ClassifierID for a Method/Operation sets the return type to a classifier element.
- A ClassifierID for an attribute sets the type of an attribute to a classifier element.

## Always prefer update over delete and recreate
If a connector needs a different type or aggregation kind, use `update_connector` / `update_connector_end`
rather than `delete_connector` + `create_connector`. Deleting a connector drops its diagram placements and any
connector-specific data that a recreate cannot restore.

The same applies to elements: if an element needs a different type, name, or other property, use `update_element`
rather than `delete_element` + `create_element`. Deleting an element drops its diagram placements, GUID, tagged
values, and any connectors attached to it — a recreate gets you a different element, not the same one changed.

## Known API limitations
- Embedded elements (Ports, ActionPins) are ordinary elements classified purely by `Type` — create them with
  `create_element` / `add_embedded_element` under a parent element, and update them with the normal
  `update_element` tool.
