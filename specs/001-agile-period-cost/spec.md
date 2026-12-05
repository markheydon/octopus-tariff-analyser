# Feature Specification: Personal Agile Period Cost

**Feature Branch**: `001-agile-period-cost`

**Created**: 2026-12-04

**Status**: Implemented (aligned with codebase as of 2026-12-05)

**Input**: User description: "Parent roadmap: specs/v1-retrospective-agile-analysis/roadmap.md -> Entry R1. Report what one import meter cost on one Agile tariff for one whole period. In scope: half-hourly consumption, matched unit rates, standing charge, period total, effective average unit rate; unmatched intervals reported, not silently filled. Deferred: alternative tariffs, monthly or peak splits, price-pattern rankings, export, gas, bill reconciliation."

## Clarifications

### Session 2026-12-04

- Q: When the report shows energy cost, standing charge, and period total, at which step is the money rounded to the nearest penny? → A: Add the unrounded half-hour charges, then round that energy cost once to the nearest penny. Round the standing-charge sum once to the nearest penny. The period total is those two amounts added.
- Q: Which half-hours must the report account for before it can call a period complete? → A: Every Europe/London half-hour from the start of the first date through the end of the last date, including short and long clock-change days. A slot missing from both readings and rates is unmatched, and the period is incomplete.
- Q: When at least one half-hour is priced but others are unmatched, what standing charge does the report show? → A: Show the full standing charge for every calendar day in the range, show energy cost for matched half-hours only, and label the period total incomplete.
- Q: How many decimal places, and which energy figure, should the effective average unit rate use? → A: Pence per kWh, to 2 decimal places, half-to-even. Divide the displayed energy cost (the once-rounded penny amount) by priced consumption.
- Q: If the requested dates include a day whose Agile rates are not all published yet, what should the report do? → A: Calculate nothing. Tell the customer the latest end date whose rates are fully published, and ask them to request a range that ends on or before that date.
- Q: Which of the customer's own Octopus account details does this slice read in order to produce the Agile period cost? → A: Read import meters, the electricity agreement on the chosen meter (which product, and the dates it covers), and half-hourly import consumption. Use the published unit rates and standing charges for that agreement. Do not read bills, payments, or contact details.
- Q: May the account and import meter pickers show a property address hint when several choices exist? → A: Yes, for disambiguation in the request form only. Read address line 1, town, and postcode from each account property row when building picker labels. Those fields MUST NOT appear on the priced historical Agile report. Bills, payments, and other contact channels are still not read.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See what Agile cost for one period (Priority: P1)

An import electricity customer chooses one smart meter and one continuous period that sits inside a single Octopus Agile agreement. For that run the product reads, from the customer's own account access, their import electricity meters, the electricity agreement on the chosen meter (which product, and the dates it covers), and half-hourly import consumption. It prices that consumption with the published unit rates and standing charges for that agreement. It does not read bills, payments, or contact details. They receive a historical cost report for that period: how much energy was used, what that energy cost at the published half-hourly rates, what the standing charge was, the period total, and the effective average unit rate. Every money figure is including VAT, and the report is labelled as what happened on Agile, not as a comparison with another tariff.

**Why this priority**: This is the question the product exists to answer first. Later slices (flat-rate comparison, monthly splits, other tariffs) all depend on a trustworthy single-period Agile cost.

**Independent Test**: Give a known set of half-hourly readings, matching Agile unit rates, and a daily standing charge for a period inside one Agile agreement. The report shows energy cost, standing charge, period total, and effective average unit rate. An independent recalculation matches to the penny: sum the unrounded half-hour charges and round that energy cost once; sum the daily standing charges and round that once; the period total is those two penny amounts added.

**Acceptance Scenarios**:

1. **Given** one import meter on a single Agile agreement for 1 to 31 March, with a reading and a unit rate for every half-hour, **When** the customer asks for that meter's Agile cost for 1 to 31 March, **Then** the report shows priced consumption, energy cost including VAT, standing charge including VAT for each calendar day, period total including VAT, and the effective average unit rate including VAT, labelled as the historical Agile cost.
2. **Given** the same complete period, **When** the customer reads the report, **Then** energy cost, standing charge, and period total are shown separately, and the period total equals energy cost plus standing charge.
3. **Given** a half-hour with a negative published unit rate and non-zero consumption, **When** the period is priced, **Then** that half-hour reduces the energy cost and remains visible as a historical Agile rate, not as an error.
4. **Given** a period that includes a spring or autumn clock change in Europe/London, **When** the period is priced, **Then** the report uses the half-hours that actually occurred (fewer or more than 48 in that local day) and does not invent or drop a slot to force a 48-slot day.
5. **Given** account access that can also see bills, payments, and broader contact details, **When** the customer asks for an Agile period cost, **Then** the priced report uses import meters, the agreement on the chosen meter, half-hourly import consumption, and the published unit rates and standing charges for that agreement. Bills and payments are neither read nor shown. Address line 1, town, and postcode may appear only as optional hints beside account numbers or meters in the request form when more than one choice exists.

---

### User Story 2 - See gaps instead of invented prices (Priority: P2)

When some half-hours on a day whose Agile rates are already fully published have no reading, or no single published unit rate covers them, the customer still gets an honest report. A day that is not yet fully published is refused instead, with no cost calculated. Those intervals are listed as unmatched. Their consumption is not given a guessed rate, is not copied from a neighbouring interval, and is not quietly omitted from the coverage statement. Energy cost includes only matched intervals. Standing charge stays the full charge for every calendar day in the range. The period total is labelled incomplete.

**Why this priority**: A total that hides missing data would answer the cost question incorrectly. Trust in the period total depends on gaps being obvious.

**Independent Test**: Remove the rate or the reading for a known half-hour. The report names that interval, excludes it from priced energy, and does not present the result as a complete period cost.

**Acceptance Scenarios**:

1. **Given** a period where one half-hour has consumption but no unit rate, and at least one other half-hour is priced, **When** the customer asks for the Agile cost, **Then** that interval is listed as unmatched with its time and consumption, it is excluded from priced consumption and from the energy cost, the standing charge is still the full charge for every calendar day in the range, and the report states that the period total is incomplete.
2. **Given** a period where one half-hour has a unit rate but no consumption reading, **When** the customer asks for the Agile cost, **Then** that interval is listed as unmatched and no consumption value is invented for it.
3. **Given** a half-hour covered by more than one unit rate, **When** the customer asks for the Agile cost, **Then** that interval is unmatched because the rate is ambiguous, and no rate is chosen automatically.
4. **Given** every half-hour in the period is unmatched, **When** the customer asks for the Agile cost, **Then** no period total is presented as the cost of the period; the report lists the gaps and states that the cost cannot be calculated.
5. **Given** a local half-hour on a day whose Agile rates are already fully published, and that half-hour appears in neither the readings nor the rates, **When** the customer asks for the Agile cost, **Then** that half-hour is listed as unmatched with no invented consumption, and the period is incomplete.
6. **Given** a requested range whose end date does not yet have a published Agile unit rate for every half-hour of that day, **When** the customer asks for the Agile cost, **Then** no cost is calculated, those unpublished half-hours are not listed as gaps, and the report names the latest end date whose rates are fully published and asks for a range that ends on or before that date.

---

### User Story 3 - Refuse a blended total when the period is not one agreement (Priority: P3)

The customer asks for a period that is not a single Agile import agreement on the chosen meter. The product does not blend agreements or pretend a non-Agile product is Agile. It explains why it stopped and gives enough information for the customer to choose a narrower period or the correct meter.

**Why this priority**: A blended or mislabelled total would be a false historical cost. Stopping is safer than a number the customer might treat as their bill.

**Independent Test**: Request a period that crosses two agreements, a period on a non-Agile import tariff, and an account with two import meters and no meter chosen. Each case produces an explanation and no Agile period total.

**Acceptance Scenarios**:

1. **Given** the chosen meter has two successive electricity agreements inside the requested dates, **When** the customer asks for one Agile period cost, **Then** no blended total is shown, and the report names each agreement and the dates it covers so the customer can request a period inside one agreement.
2. **Given** the only agreement in the period is an import electricity tariff that is not Agile, **When** the customer asks for an Agile period cost, **Then** no Agile cost is calculated, and the report states that this slice only prices an Agile agreement the customer was actually on.
3. **Given** the account has more than one import electricity meter and the customer has not chosen one, **When** they open the report page, **Then** the meters are listed in the request form (MPAN, serial, and optional property hint) and no meter is selected automatically; the run button stays disabled until they choose one.
4. **Given** the account has exactly one import electricity meter, **When** the customer opens the report page, **Then** that meter is used without an extra picker step.

---

### Edge Cases

- A requested period with no consumption readings at all does not produce a standing-charge-only total disguised as an Agile energy cost.
- A requested range that includes a day whose Agile unit rates are not all published yet produces no cost. The report names the latest end date whose rates are fully published and asks for a range that ends on or before that date. Those unpublished half-hours are not listed as unmatched gaps.
- Zero consumption on a half-hour that has a unit rate counts as matched: it adds nothing to energy cost and remains in priced consumption.
- A period of a single calendar day is valid. A period that is not a whole local calendar day is rejected with a prompt to use whole dates, so standing charge is not prorated by the hour in this slice.
- Standing charge rates that change by calendar day inside one agreement are summed day by day. They are not a reason to refuse the period.
- The effective average unit rate is the displayed energy cost (the once-rounded penny amount) divided by priced consumption, shown in pence per kWh to 2 decimal places using half-to-even rounding. When priced consumption is zero, the report says the average is not applicable instead of showing a divided-by-zero result.
- Negative energy cost (prices low enough that energy was a credit) is allowed. The period total is energy cost plus standing charge and may be lower than the standing charge alone.
- The customer can tell that this report is a historical Agile cost and is not an Octopus bill, a bill reconciliation, or a comparison with another tariff.
- Export, gas, flat-rate comparison, monthly or peak splits, and rankings of cheap or expensive slots do not appear in the result.
- Bills and payments are not read from the account and do not appear in the report. Address line 1, town, and postcode are read only to label account and meter choices in the request form; they do not appear on the priced Agile report.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The customer MUST be able to request the historical electricity cost for one import meter, one whole local date range, and the Agile agreement that applied to that meter for the entire range.
- **FR-002**: The report MUST be labelled as a historical Agile cost: what that consumption cost on the Agile agreement the customer was on, using published rates. It MUST NOT be presented as an official Octopus bill or as a comparison with another tariff.
- **FR-003**: Every money amount the customer sees MUST be including VAT, and the report MUST state that basis.
- **FR-004**: The report MUST show, for a complete period: priced consumption, energy cost, standing charge, the number of local calendar days charged, period total (energy cost plus standing charge), and effective average unit rate.
- **FR-005**: Before a half-hour is priced, its consumption MUST be rounded to 0.01 kWh using half-to-even rounding. The unit rate MUST be applied only after that rounding.
- **FR-006**: Each priced half-hour charge MUST be rounded consumption multiplied by its unit rate, with no penny rounding on that charge. Energy cost MUST be the sum of those charges, rounded once to the nearest penny using half-to-even. Standing charge MUST be the sum of the daily standing charges from FR-007, rounded once to the nearest penny using half-to-even. The period total MUST be those two rounded amounts added, with no further rounding. Displayed money totals MUST be in pounds sterling. The customer MUST be able to see energy cost and standing charge separately from the period total.
- **FR-007**: The standing charge summed in FR-006 MUST include the including-VAT daily standing charge for each Europe/London calendar day in the requested range, using the rate that applied on that day within the single agreement. When at least one half-hour is priced, that full-day sum MUST still be shown if other half-hours are unmatched, and it MUST NOT be reduced for those gaps. When no half-hour can be priced, FR-011 applies and this sum MUST NOT be presented as the cost of the period.
- **FR-008**: The effective average unit rate MUST be the displayed energy cost from FR-006 (the once-rounded penny amount) divided by priced consumption after 0.01 kWh rounding. It MUST be shown in pence per kWh to 2 decimal places using half-to-even rounding, and it MUST exclude standing charge. When priced consumption is zero, the average MUST be reported as not applicable.
- **FR-009**: On a range that has passed FR-019, a half-hour MUST be priced only when it has exactly one consumption reading and exactly one unit rate covering that interval. Otherwise it MUST be reported as unmatched and MUST NOT be given an estimated, interpolated, or neighbouring rate.
- **FR-010**: For a range that has passed FR-019, unmatched intervals MUST be visible in the report with their local start time and, when a reading exists, their consumption. A half-hour in the expected set with neither a reading nor a rate MUST still be listed as unmatched, with no invented consumption. Energy cost and priced consumption MUST exclude unmatched intervals. Whenever any expected half-hour is unmatched and at least one half-hour is priced, the period total (full standing charge plus partial energy cost) MUST be labelled incomplete.
- **FR-011**: If no half-hour in the range can be priced, the product MUST NOT present a period total as the Agile cost of that period.
- **FR-012**: The expected half-hours MUST be every Europe/London half-hour from the start of the first requested date through the end of the last requested date, including short and long days at clock changes. The report MUST NOT assume every local day has 48 half-hours. The period is complete only when every expected half-hour is priced.
- **FR-013**: If more than one electricity agreement overlaps the requested range on the chosen meter, the product MUST NOT blend them into one total. It MUST name each agreement and the dates it covers within the range, and it MUST stop without an Agile period cost.
- **FR-014**: If the single agreement in range is not an Octopus Agile import electricity tariff, the product MUST stop without calculating an Agile cost and MUST say that this slice only prices Agile on the agreement the customer was on.
- **FR-015**: If the account has more than one import electricity meter, the customer MUST choose one in the request form before a cost is calculated. If the account has exactly one, that meter MUST be selected automatically when the page loads. If the API key is linked to more than one account, the customer MUST choose an account in the request form before meters load; a single linked account MUST be selected automatically on load.
- **FR-016**: The requested range MUST be whole Europe/London calendar dates. A range that starts or ends mid-day MUST be rejected with an explanation, not prorated.
- **FR-017**: The product MUST NOT, in this slice, compare another tariff, split results by month or by the 16:00-19:00 peak window, rank cheap or expensive intervals, analyse export or gas, or reconcile the result to a bill.
- **FR-018**: Account access, meter identifiers, and consumption MUST stay with the customer for the run. The product MUST NOT require those details or readings to be saved in shared project materials for the report to be produced.
- **FR-019**: If any Europe/London calendar day in the requested range does not yet have a published Agile unit rate for every expected half-hour of that day, the product MUST calculate no cost for the range. It MUST name the latest end date whose rates are fully published and MUST ask the customer to request a range that ends on or before that date. Those unpublished half-hours MUST NOT be listed as unmatched gaps and MUST NOT produce an incomplete period total.
- **FR-020**: Using the customer's account access for that run, the product MUST read import electricity meters, the electricity agreement on the chosen meter (which product, and the dates it covers), and half-hourly import consumption. Unit rates and standing charges MUST be the published unit rates and standing charges for that agreement. The product MUST NOT read bills or payments. It MAY read address line 1, town, and postcode from account properties solely to label account and meter pickers in the request form; those fields MUST NOT appear on the priced historical Agile report.

### Key Entities *(include if feature involves data)*

- **Analysis request**: One import meter, an inclusive Europe/London start date and end date, and the customer's own account access for that run. That access is used to read import electricity meters, the agreement on the chosen meter, and half-hourly import consumption. It is not used to read bills or payments. Address fields may be used only for request-form picker labels when disambiguating accounts or meters.
- **Supply agreement**: The import electricity agreement on that meter, including whether it is Agile, the product, the dates it covers, and the published daily standing charge that applied on each date.
- **Half-hour interval**: A local half-hour with optional consumption (kWh) and optional published unit rate, classified as priced or unmatched.
- **Period cost report**: Historical Agile result containing coverage (complete or incomplete), priced and unpriced consumption, energy cost, standing charge, period total, effective average unit rate, VAT basis, and any unmatched intervals or blocking explanation.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: For a complete period of up to 366 days on one Agile agreement, a customer can obtain energy cost, standing charge, period total, and effective average unit rate in a single request, without assembling half-hourly rates by hand.
- **SC-002**: For every complete worked example where readings, rates, and standing charges are known, an independent recalculation using the stated rounding and VAT rules matches the reported period total to the penny in 100% of cases.
- **SC-003**: In any period whose Agile rates are already fully published, and which has at least one missing reading or missing or ambiguous rate, a reviewer can identify every unmatched half-hour from the report, and zero of those half-hours contribute a guessed price to the energy cost.
- **SC-004**: In 100% of trials where the requested dates cross two agreements, or the agreement is not Agile, the customer receives no blended or mislabelled Agile total, and the explanation names the blocking condition.
- **SC-005**: In 100% of trials where the requested range includes a day whose Agile rates are not all published yet, the customer receives no cost, and the explanation names the latest end date whose rates are fully published.
- **SC-006**: *(Post-launch usability KPI, not a buildable implementation gate.)* At least 90% of first-time users in a trial can state, from the report alone, the period total, whether it is complete, and that the figures include VAT and are not an official bill.

## Assumptions

- The customer is an Octopus import electricity customer (or a contributor using an authorised account) who wants a retrospective Agile cost, not a quote or a forecast.
- "One whole period" means an inclusive range of Europe/London calendar dates. Standing charge is counted once per calendar day, not by the hour. Hourly proration is out of scope.
- Account access for the run supplies import electricity meters, the electricity agreement on the chosen meter (which product, and the dates it covers), and half-hourly import consumption. Unit rates and standing charges are the published unit rates and standing charges for that agreement. Bills and payments are not read. Address line 1, town, and postcode may be read for picker labels only. If a requested day is not yet fully published, the request is refused under FR-019 rather than priced. This slice does not search the public catalogue for alternative products.
- Unit rates and standing charges are the including-VAT amounts a customer would recognise from published Agile prices. Currency is pounds sterling.
- Effective average unit rate is an energy-only figure in pence per kWh to 2 decimal places (standing charge excluded) so it can be compared later with a flat unit rate. That comparison is a later slice.
- A partial report is allowed only when at least one half-hour prices successfully and the incompleteness is explicit. Energy cost then covers matched half-hours only. Standing charge remains the full daily sum for the range. No readings at all is a failure, not a zero-energy bill and not a standing-charge-only total.
- Days inside one agreement may use different standing charge amounts; summing those days is still one agreement.
- Clock-change days are priced on the half-hours that exist in local time. Peak-window highlighting is deferred.
- The first delivery is a single-user local run. Saved histories, multi-user accounts, and a shared hosted service are out of scope.
- Calculation behaviour that is already agreed for this roadmap (including VAT, 0.01 kWh half-to-even before pricing, no blending of agreements) stays as documented for readers. Changing those rules requires an explicit decision record, not a silent change in this slice.
- Parent roadmap entry R1. Successors R2 to R6 are out of scope except that this report must be a sound historical input for them later.
