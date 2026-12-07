# Customer replay coverage and Phase 1 scope

Read-only audit, 2026-11-02. Sources: the supplied Charlotte IFC PDF (JE3.01, JE3.02, JE3.03 and JE4.01), the Charlotte BOM, and the engineer's [Phase 1 response](../research/references/engineer-phase-1-response.md). This is a coverage audit, not engineering approval.

The engineer's section 3 supplies small completed examples and asks for a complete workflow. It does not prescribe reconstructing every member of the 91-joist Charlotte project as a release gate. Our [baseline mapping](11-phase-1-requirements.md) proposed that larger benchmark. The car-wash replay now exercises placement, property edits, marking, persistence, native DWG and Excel output for twelve observed members. Full-project reconstruction is useful expanded regression coverage; it must not be confused with a missing placement capability.

| Drawing portion | Available evidence | Remaining benchmark work |
|---|---|---|
| Car wash: 12 joists | Exact source mark order, station chain, inside faces and physical wall widths; BOM J15–J18. | Implemented and independently checked; detailing-team acceptance pending. |
| Low roof: 37 joists | Twenty main joists have dimensioned stations and A–B bearings. Eleven J8 stations reconcile across the 593.5-inch A–C chain with 158.75-inch references. Three J7 and three J9 substitutes have transverse stations and 66-/64.5-inch reference lengths. | Additional fixture construction is feasible from provided information; not missing engineering inputs. |
| High roof: 16 main joists | Printed chain: 4×49.5 + 6×65.3125 + 59.25 + 68.375 + 68.375 + 4×49.125 = 982.375 inches. Printed overall dimension: 982.5 inches. | A faithful replay must preserve the 1/8-inch inconsistency or state a dimension-precedence assumption. Neither number should silently replace the other. |
| High roof: 26 substitutes | Quantities, lengths, extensions and notes already transcribed in the full BOM benchmark. | Bearing/station reconciliation against JE3.02 and JE4.01 details 5/6 is not yet performed; it has not been established as impossible. |

The read-only audit found no additional placement software defect. Current offsets, support links, end inputs and marking operations can represent these members. Full91 placement validation, source pixel parity, actual Windows execution and target AutoCAD acceptance remain distinct activities. The supplied full BOM benchmark already reconciles all18 marks/91 quantities, printed end columns and fourteen note definitions.
