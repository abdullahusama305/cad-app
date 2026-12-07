## Software Development Requirements – Phase 1

### 1. What must the first version accomplish?

**Phase 1 will focus on the Joist Detailing module only.** The first version should cover the complete joist detailing workflow, including 2D joist drawings and automatic Bill of Materials generation.

However, the software architecture should be developed in a way that allows us to **add the Deck Detailing module as Phase 2** after Phase 1 is completed. The Phase 1 development should therefore not restrict or prevent future deck-detailing functionality.

The intended end result of the software is to:

* Create 2D joist detailing drawings.
* Automatically calculate and generate the Bill of Materials (BOM).
* Maintain joist properties and project information throughout the drawing process.
* Automatically update the BOM as changes are made to the drawings.

I have attached sample drawings and their corresponding BOM. These samples represent the type of final output we expect from the software.

---

### 2. What should the software calculate?

The software should use **SJI joist series, load tables, spans, and project inputs** to validate the joist designation.

For example, the user may select or enter a joist series such as:

* 24K
* 24LH
* 24DLH
* etc.

The software should then use the applicable **SJI load tables and TL/LL values** to determine the appropriate standard designation.

The software must also validate the selected designation against its applicable limits.

For example, if **24K4** is entered for a span that exceeds the allowable range for that designation, such as **48'-1" when 24K4 is limited to 48'-0"**, the software should identify the issue and display a message such as:

> **Non-Standard Designation**
> The selected joist designation is outside its applicable standard span/load range.
> **Do you still want to keep this designation?**
> **Yes / No**

This validation should prevent accidental use of an incorrect designation while still allowing the user to proceed when a specific non-standard condition is intentionally required.

As the user creates and modifies the drawing, the software should continuously maintain the relevant joist properties and automatically update the BOM.

For example:

* Joist center-to-center length should be calculated automatically.
* If a joist extension is added through the applicable section/detail input, the extension should automatically be **added to or subtracted from the center-to-center length**, as applicable, to calculate the overall joist length.
* Changes to joist properties should automatically update the corresponding BOM information.

---

### 3. Can they provide one small, completed example?

Yes. **Sample projects, drawings, and corresponding Bills of Materials will be provided.**

I have attached a sample drawing along with its BOM to demonstrate the expected output.

I will also provide additional videos explaining the detailing workflow and how the BOM is generated.

For the BOM, the software should identify joists with the **same applicable properties and notes under the same Piece Mark**. If any relevant property changes, the software should automatically assign a **different Piece Mark**.

For example, joists with the same:

* Designation
* Overall length
* Extensions
* Seat/bearing requirements
* Relevant properties
* Notes

should be grouped under the same Piece Mark where applicable.

If one of these relevant properties changes, the software should recognize it as a different piece and assign a different Piece Mark.

I will provide a separate video specifically explaining our BOM and Piece Marking process.

---

### 4. Which reference data should we use?

The primary reference data shall be the **Steel Joist Institute (SJI)** standards and publications.

The software should incorporate the applicable:

* SJI Joist Load Tables
* SJI Code of Standard Practice
* SJI ASD design/load tables
* Applicable tables for K-Series, KCS, LH-Series, DLH-Series, and other required joist types
* SJI designation and loading criteria

The applicable SJI reference material should be installed/available as part of the software's reference database so that the software can use the required information for validation and calculations.

The software should be **general and not manufacturer-specific**. It should not be restricted to one manufacturer's joist products.

However, the software can incorporate common detailing practices used by established manufacturers and suppliers, including practices associated with **Canam Steel Corporation, Canam Group, and New Millennium**, where those practices are consistent with the applicable project requirements and SJI standards.

The software should also be designed so that additional reference tables or manufacturer-specific data can be added in the future without changing the core software structure.

---

### 5. Which file formats are essential?

For the drawing workflow, the software should support an output that can be transferred into **AutoCAD** for final detailing and production.

Our current workflow is:

**Software → Transfer/Export Drawing → AutoCAD → Final Detailing → PDF**

The drawings should maintain the required scale, with our standard working scale being:

> **1/8" = 1'-0"**

The final drawings will be worked on and printed from AutoCAD at the required project scale.

The standard sheet size for our final drawings will be:

> **24" × 36"**

For the Bill of Materials, the software should provide an **Excel export**.

The Excel BOM should follow the **same structure, format, and information pattern as the sample BOM** that we will provide.

Therefore, the key outputs for Phase 1 are:

1. **2D Joist Drawings**
2. **AutoCAD-compatible drawing output/workflow**
3. **Excel Bill of Materials**
4. **Automatic Piece Mark generation**
5. **Automatic BOM updates based on drawing/property changes**

---

### 6. Who will review correctness?

Our **joist detailing team will be responsible for reviewing the software's workflow, calculations, drawing output, and overall correctness**.

The team will continuously review the development and provide feedback on:

* Joist detailing workflow
* Joist geometry
* Designation validation
* SJI table implementation
* BOM calculations
* Piece Marking
* Extensions
* Dimensions
* Drawing output
* Special detailing conditions
* Errors or inconsistencies in the existing software/workflow

Where the existing videos or reference software are unclear or ambiguous, our detailing team will provide the required clarification and confirm the intended workflow.

### Development Starting Point

**Please start by reviewing all the videos and reference material we provide.** These videos will explain the existing workflow, software functions, drawing process, joist properties, and BOM generation.

The development should first focus on understanding and documenting the existing workflow before implementing the Phase 1 Joist Detailing module.