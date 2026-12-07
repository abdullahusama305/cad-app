# Family/depth selection and live engineering review

Status: V39 software implementation; regression tests are `EngineeringReviewSpecs`. These are implementation decisions responding to written engineer requirements, not claims about unseen video interactions.

## Requirement and scope

The engineer's [Phase 1 response, §2](../research/references/engineer-phase-1-response.md) asks for `24K`, `24LH` and `24DLH` requests to produce a standard designation from span and TL/LL, with Yes/No retention when a designation is outside its range. The additional-instructions review requires exact reference names, separate existence and suitability states, and visible unknowns. The numeric source and calculation boundaries remain those documented in [the versioned SJI profile](50-sji-series-reference-checks.md).

| Input | Implemented meaning |
|---|---|
| `K`, `KCS`, `LH`, `DLH` | Search only that series, using the current member inputs. |
| `24K`, `24KCS`, `24LH`, `52DLH` | Search only that series and exact nominal depth, in inches. |
| `24DLH` | Explicit no match in the installed published catalog. Show available depths; never replace it with LH or a deeper DLH. |
| Complete name such as `24KCS3` | A designation, not a family/depth query. Exact-name verification and load screening remain separate checks. |

Family/depth text is a search request, not a new catalog designation. Candidate order is approximate published weight, nominal depth, then exact name. Query depth also intersects any separate min/max filters. Missing inputs, special geometry, absent series/depth, and no passing result give distinct explanations. An empty result never changes members. Batch selection previews all selected members before applying one undoable transaction.

## Desktop workflow

Joist Properties → Loads and reference checks contains explicit service TL/LL, span adjustment, span explanation, self-weight treatment and live-deflection denominator. Find passing candidates evaluates these inputs against the installed catalog. Use selected candidate records the complete published name and source fingerprint in the editable draft; Cancel leaves the project untouched. Changing inputs after finding candidates requires a candidate that still passes the new inputs. A family/depth query entered in General cannot be saved as an invented designation.

The single-member catalog tool and batch candidate dialog accept the same family/depth query syntax. All three routes use the same core filter and published data.

## Immediate changes and review decisions

Every drawing refresh after a committed edit recomputes current engineering status, including reference geometry changed through linked supports or grid lines. A persistent banner reports load/span issues, unverified designation names, retained exceptions and issues newly introduced or changed since the previous drawing state. It opens a member-by-member review with complete reasons and stale selection information. It does not open a modal for every member of a batch.

| Review action | Behavior |
|---|---|
| Keep selected failed/unsupported designations → Yes | Requires reviewer and reason; records current-input acknowledgements in one atomic edit. The underlying failed/unsupported result remains visible. |
| Same prompt → No | Makes no change and leaves the issue unresolved. It does not silently revert geometry. |
| Undo last project edit | Reverts the complete previous transaction, including geometry, piece marks, selections and acknowledgements. Available in both banner and review dialog. |
| Missing inputs/reference data | Cannot be acknowledged as a load-table exception; provide the missing information. |
| Edit after retention | The fingerprint expires; the member reappears as requiring load review. Undo restores the previous current acknowledgement. |

Designation-name verification remains separate from the numeric table check: an explicitly unverified name still appears even when a numeric table check passes. A stale candidate selection is disclosed in the review details; a fresh numeric pass is still a pass for the current supported calculation.

No new project schema is needed for the query or banner. Acknowledgements, table inputs and selection stamps use existing persisted records. The extended KCS/DLH catalog continues to use the schema-24 promotion described in the reference guide.

DWG export reports carry the current plan's failed, unsupported or missing engineering checks, retained/expired acknowledgements and expired candidate selections even when a custom title block replaces the default title text. Identical issues for the same piece mark and designation are grouped with an explicit member count; differing reasons or acknowledgement states stay separate. The warnings do not change existing drafting export availability. Blank additional pages and external-reference-only outputs do not imply model checks. Excel's engineering-check sheet already reports the current calculation and acknowledgement state.

## Regression coverage

`EngineeringReviewSpecs` covers all four families, exact depth filters, unsupported `24DLH`, no partial candidate batch, draft-only candidate selection and stale rejection, support and linked-grid edits changing a pass to outside limits, bulk designation and load edits, missing inputs/catalog, atomic exception retention, rejected mixed batches, expired acknowledgements, stale selections, unverified names, exact snapshot restoration with Undo, and engineering warnings through native custom-template DWG export with unchanged export availability and plan scope. Desktop rendering/interaction acceptance remains a separate runtime check; these tests exercise the shared state used by the UI.
