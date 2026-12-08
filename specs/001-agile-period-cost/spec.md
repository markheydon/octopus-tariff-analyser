# Feature Specification: Personal Agile period cost

**Feature Branch**: `001-agile-period-cost`

**Created**: 2026-12-08

**Status**: Draft

**Input**: Parent roadmap: `specs/retrospective-agile-analysis/roadmap.md` → entry **R1**.

Answer this question: "For this one import electricity meter, on this one Agile tariff, over this whole analysis period, what did it actually cost?"

Show retrospective money from real half-hourly consumption and published Agile unit rates, plus standing charge, rolled up to a period total and an effective average unit rate.

Where more than one account or meter is linked to the customer, the screen must make it obvious which is which. An account needs more than its account number, such as the property address. A meter needs a plain label such as gas or electricity, because a householder is unlikely to recognise a meter id. The screen is for a household, so it should feel like a consumer product: clear figures and a graph where a graph explains the period, rather than a dense business report.

## Clarifications

### Session 2026-12-08

- Q: When a half-hour has missing consumption (not zero, not “use but no published rate”), how should those intervals be reported alongside FR-011 rate gaps? → A: Two labelled sections—missing readings vs no published rate; both excluded from energy and included kWh; separate counts (and times per FR-011 where applicable).
- Q: How should daily consumption and daily energy cost appear together in the one required graph (FR-017)? → A: One chart visible at a time; customer selects daily energy cost (default) or daily consumption; same UK date axis; cost view is the priority and is shown first.
- Q: When there are many gap half-hours, how should FR-011 list their times on screen? → A: Total count plus a capped initial list; explicit control to reveal the full list in place.
- Q: How many gap half-hour times are shown before **Show all** (same cap for both gap types)? → A: 10.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See what Agile actually cost (Priority: P1)

A householder who already has half-hourly import electricity on Octopus Agile chooses one property's import meter and a period, and sees what that use cost on the Agile tariff that applied at the time. The screen leads with the period total, shows the energy charge and the standing charge that make it up, shows how much electricity was included, and shows the effective average unit rate. A selectable daily chart shows how energy cost varied across the period by default, with daily consumption available as the other view (one chart at a time, same dates). The result is labelled as what actually happened, including VAT, and is clearly a personal retrospective, not an Octopus bill.

**Why this priority**: This is the question R1 exists to answer. Without a trustworthy period total, later comparisons have nothing to stand on.

**Independent Test**: Using a known set of half-hourly readings, published Agile unit rates, and a published standing charge for one import meter and one Agile agreement, confirm the screen shows the period total, the standing charge, the effective average unit rate, a daily graph, and the VAT and historical-fact wording, and that those money figures match the calculation rules in this specification to the penny.

**Acceptance Scenarios**:

1. **Given** one import electricity meter on a single Agile agreement for the whole chosen period, and a published unit rate for every half-hour that has consumption, **When** the customer asks for that period, **Then** the screen shows a VAT-inclusive period total made of the energy charge plus the standing charge, the included kWh, and the effective average unit rate, and it names the property and that the meter is electricity import.
2. **Given** the same complete period, **When** the result is shown, **Then** the customer sees one daily chart at a time on a UK calendar date axis, defaulting to daily energy cost in pounds, can switch to daily electricity consumption in kWh, and can read the period total without opening a half-hourly table.
3. **Given** a half-hour whose published Agile unit rate is negative, **When** the period is costed, **Then** that half-hour reduces the energy charge, and a negative period total is shown as a credit for the period, still labelled as a historical fact including VAT.
4. **Given** the result is on screen, **When** the customer reads it, **Then** it states that the figures include VAT and describe what the consumption cost on Agile at the time, and it does not present them as an amount owed or as an official supplier bill.
5. **Given** the customer has chosen a period and the figures are still being prepared, **When** they look at the screen, **Then** they see a clear in-progress state until the result or a failure replaces it.
6. **Given** one half-hour in the period has consumption and no published unit rate, **When** the period is costed, **Then** that half-hour is absent from the energy charge and from the average-rate kWh, and the screen shows a **no published rate** summary with how many half-hours, their combined kWh, their times, and that the energy total does not cover the whole period.
6a. **Given** one half-hour in the period has missing consumption (not zero), **When** the period is costed, **Then** that half-hour is absent from the energy charge and from the average-rate kWh, and the screen shows a separate **missing readings** summary with the count and times (not merged into the no-published-rate summary), and states that the energy total does not cover the whole period.
7. **Given** the chosen dates overlap two electricity agreements, **When** the customer asks for a cost, **Then** they see an explanation that the period must be narrowed to one agreement, and they do not see a blended period total.
8. **Given** the meter has a single current Agile import agreement and the customer has not chosen dates yet, **When** the result is first prepared, **Then** the period is the agreement's coverage ending yesterday, and no longer than the last 12 months.
9. **Given** every included half-hour rounds to 0.00 kWh, or no half-hour is included, **When** the period is costed, **Then** the standing charge for covered days is shown, the effective average unit rate is omitted, and the screen says there is no included electricity from which to average a unit rate.

---

### User Story 2 - Tell accounts and meters apart (Priority: P2)

A householder linked to more than one Octopus account, or to more than one meter, can see which account is which home and which meter is gas, electricity import, or electricity export, before any cost is shown. They do not have to remember an account number or a meter id to pick the import electricity meter this question is about.

**Why this priority**: The cost answer is only useful if it is obviously for the right home and the right meter. A single-account, single-meter customer still gets the period cost from Story 1; this story is the difference between a guess and a confident choice when several are linked.

**Independent Test**: Present one customer whose access covers two accounts at different addresses, and one account with both an electricity import meter and a gas meter. Confirm each account shows its address as well as its account number, each meter shows a plain fuel label, and the cost question can be asked only for the electricity import meter on Agile.

**Acceptance Scenarios**:

1. **Given** the customer can open two accounts at different addresses, **When** they choose an account, **Then** each choice shows the account number and the property address, and the chosen account's address stays visible with the result.
2. **Given** an account has an electricity import meter and a gas meter, **When** the customer views the meters, **Then** each meter is labelled in everyday words (electricity import, electricity export, or gas), and the meter id is secondary to that label.
3. **Given** only one account and one electricity import meter, **When** the customer arrives, **Then** that account and meter are already selected, and the address and "electricity import" label are still shown.
4. **Given** the customer selects a gas meter or an electricity export meter, **When** they look for a period cost, **Then** the screen explains that this question covers one electricity import meter on Agile, and it does not show a gas or export cost.

---

### Edge Cases

- A half-hour has consumption but no published Agile unit rate. That half-hour is left out of the energy charge and out of the kWh used for the average rate. The screen states how many half-hours were left out, their combined kWh, and when they occurred (capped list first, full times available in place). It does not invent a rate or treat the gap as zero use.
- Readings are missing for part of the period, as distinct from half-hours that were reported as zero. Those half-hours are left out of the energy charge, included kWh, and the average rate, and are **not** mixed into the “no published rate” exclusion summary. The screen shows a separate **missing readings** section with its count and the times of those half-hours (capped list first, full times available in place; no kWh total, because consumption was not reported). Reported zeros stay in the total as zero consumption. Standing charge for covered days is still included. Together with any rate-gap exclusions, the screen states that the energy total does not cover the whole period.
- The chosen period contains more than one electricity agreement. The screen reports that, does not blend the agreements into one total, and does not show a single combined cost. The customer can shorten the period to one agreement.
- The selected agreement is not Octopus Agile for import electricity. The screen explains that this question is only for Agile import electricity and does not price another tariff.
- The period includes a day whose Agile prices are not all published yet (a normal short price day before the next day's rates appear). Half-hours with no consumption and no rate are not listed as gaps. Half-hours that do have consumption but still have no rate are excluded and reported, and the total is marked incomplete.
- The period crosses the spring clock change (a skipped hour) or the autumn clock change (a repeated hour). Only half-hours that actually occurred are costed. The skipped hour is not invented. Both occurrences of the repeated hour are kept as separate half-hours.
- Included consumption is zero, or every half-hour with consumption was excluded. The standing charge for covered days is still shown. The effective average unit rate is not shown, and the screen says there is no included electricity from which to average a unit rate.
- The published standing charge changes during the single Agile agreement. Each local calendar day uses the standing charge in force that day. A standing-charge change is not treated as a second agreement.
- The supplier returns no property address. The account still shows its account number, with a plain statement that no address is available, rather than a bare number with no explanation.
- Preparing the result fails (access rejected, supplier unavailable, or the period cannot be read). The screen says what failed and that the customer can try again. It does not show a partial total as if it were complete, and it does not reveal the customer's access secret.
- The period total is negative because negative unit rates outweigh the standing charge. It is shown as a credit, still including VAT, still a historical fact.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The customer MUST be able to ask, for one electricity import meter and one analysis period, what that meter's consumption cost on the single Octopus Agile agreement in force for the whole period.
- **FR-002**: The customer MUST choose the analysis period as a start date and an end date. Both dates are inclusive UK calendar dates. The period includes every half-hour whose start falls on those dates in UK local time, from the start of the start date up to but not including the start of the day after the end date.
- **FR-003**: On arrival, the period MUST default to the longest span that ends yesterday (UK) and sits inside the meter's current Agile import agreement, limited to the last 12 months. The customer MUST be able to change the dates.
- **FR-004**: The result MUST use the meter's recorded half-hourly import consumption and the published Agile unit rates and standing charges that applied at those times. VAT MUST NOT be added again on top of published VAT-inclusive rates.
- **FR-005**: Before a unit rate is applied, each half-hour's consumption MUST be rounded to 0.01 kWh using half-to-even rounding. The worked example 1.005 kWh rounds to 1.00 kWh, and 1.015 kWh rounds to 1.02 kWh.
- **FR-006**: Each included half-hour's energy charge, in pence, MUST equal its rounded kWh multiplied by the published VAT-inclusive unit rate in pence per kWh for the rate window that contains that half-hour's start. Individual half-hours MUST NOT be rounded to the nearest penny.
- **FR-007**: The displayed energy charge MUST be the sum of those included half-hour charges, rounded half away from zero to the nearest penny. A sum of 100.5 pence rounds to 101 pence. A sum of -100.5 pence rounds to -101 pence.
- **FR-008**: A local calendar day MUST attract standing charge when the single Agile agreement covers any part of that day. That day's charge MUST be the published VAT-inclusive standing charge in pence per day in force on that day. The displayed standing charge MUST be the sum of those daily charges, rounded half away from zero to the nearest penny.
- **FR-009**: The period total MUST be the displayed energy charge plus the displayed standing charge, both already in whole pence. It MUST be shown in pounds and pence. A negative total MUST be labelled as a credit.
- **FR-010**: The effective average unit rate MUST be the unrounded sum of included half-hour energy charges, in pence, divided by the sum of included rounded kWh. It MUST be displayed in pence per kWh to two decimal places, rounded half away from zero. It MUST be described as the average unit rate paid for the included electricity. Standing charge MUST stay outside this rate. When included kWh is zero, the rate MUST be omitted and the reason stated.
- **FR-011**: Consumption with no matching published unit rate MUST be excluded from the energy charge, from included kWh, and from the average rate. The result MUST report, under a clear **no published rate** label, the count of those excluded half-hours, their combined unrounded kWh, and their times. Excluded consumption MUST NOT be filled with a guessed rate or with zero. Missing consumption (no reported value, distinct from zero) MUST be excluded the same way from energy, included kWh, and the average rate, but MUST be reported separately under a **missing readings** label with the count and times only (no combined kWh). For either gap type, the total count MUST always be visible. Times MUST be listed with up to **10** half-hour start times shown initially on the result screen and an explicit in-place control (for example **Show all**) that reveals every listed half-hour start time when the count exceeds 10. The cap of 10 MUST apply the same way to both gap types. The result MUST state that the energy total does not cover the whole period when either kind of gap is present.
- **FR-012**: When any included figure is missing coverage for the chosen period (missing readings, rate gaps, or both), the screen MUST say the period total is incomplete. It MUST still show the standing charge for covered days and the energy charge for matched half-hours.
- **FR-013**: When more than one electricity agreement overlaps the chosen period, the product MUST detect that overlap, MUST NOT blend the agreements, and MUST NOT present one combined cost. It MUST tell the customer that the period needs to be narrowed to a single agreement.
- **FR-014**: The product MUST price this question only for an import electricity meter on an Octopus Agile agreement (half-hourly import unit rates). Any other fuel, export meter, or non-Agile tariff MUST be refused with an explanation, and MUST NOT be given an Agile period cost.
- **FR-015**: Every money figure on the result MUST be VAT-inclusive, and the result MUST say that it includes VAT. The result MUST call itself a historical fact: what this consumption cost on Agile at the time. It MUST NOT be presented as a bill, as money the customer owes, or as an official supplier statement.
- **FR-016**: The result screen MUST show, as readable figures, the period total, the energy charge, the standing charge, the included kWh, and the effective average unit rate when FR-010 allows one. These figures MUST be visible without reading a table of every half-hour.
- **FR-017**: When the period contains at least one included day, the result MUST include a **daily chart** area that shows **exactly one** chart at a time on a shared UK calendar date axis. The customer MUST be able to select **daily energy cost** (pounds, energy only, no standing charge per day) or **daily electricity consumption** (kWh from included half-hours only). **Daily energy cost** MUST be the default selection and the first option in the control. Daily totals MUST use the same aggregation rules as the period figures (included half-hours only; standing charge stays in the headline total, not in daily cost bars). Plain axis and series labels MUST name date, kWh, or pounds as appropriate. The chart supports the period total. It MUST NOT show both metrics overlaid or side by side at once, MUST NOT rank individual half-hours, MUST NOT split out the 16:00-19:00 peak, and MUST NOT compare another tariff.
- **FR-018**: The screen MUST read as a household summary: a short headline, the figures in FR-016, the graph in FR-017, and plain language. The primary view MUST NOT be a grid of every half-hour or a report laid out for a business user.
- **FR-019**: Each account the customer can open MUST show its account number and its property address together. When the supplier has no address, the account MUST show the account number and an explicit note that no address is available. The selected account's identifying details MUST remain visible beside the cost.
- **FR-020**: Each meter MUST be labelled in everyday words with its fuel and, for electricity, whether it is import or export. A meter id MAY appear as secondary detail and MUST NOT be the only way to tell meters apart. When one account has meters at more than one property, each meter MUST also show that property's address.
- **FR-021**: When the customer's access contains exactly one account and exactly one electricity import meter on Agile, that pair MUST be selected by default, with the address and electricity-import label still visible. When several accounts or several meters exist, the customer MUST choose before a cost is shown.
- **FR-022**: The customer MUST see only accounts and meters their own Octopus access is allowed to open. A failed access check MUST stop the request. Failures MUST state what failed and that the customer can try again. Failures MUST NOT reveal the access secret, and MUST NOT dump the period's consumption in the error.
- **FR-023**: While account, meter, or cost information is being prepared, the screen MUST show a distinct in-progress state for the whole wait, and MUST replace it with the result or the failure when the wait ends. It MUST NOT show a finished total while preparation is still running.
- **FR-024**: The same inputs MUST produce the same penny totals and the same average unit rate whenever the rules in FR-005 to FR-011 are applied, including when the supplier cannot be contacted, so a reviewer can recompute a result from recorded consumption and published rates.
- **FR-025**: This slice MUST NOT include a flat-rate comparison, a break-even unit rate, a monthly or peak-window report, a ranking of cheap or expensive half-hours, a cost for any non-Agile tariff, a gas cost, an export cost, a forecast, switching, or a reconciliation to an Octopus bill.

### Key Entities

- **Customer access**: The customer's own permission to open their Octopus accounts. It is a secret and is never shown back in a result or an error.
- **Account**: An Octopus account the customer can open, identified by an account number and one or more property addresses.
- **Property**: A home on an account, identified by its postal address, with one or more meters.
- **Meter**: A meter at a property, distinguished by fuel (electricity or gas) and, for electricity, import or export. The meter id is supporting detail. Only an electricity import meter can be costed in this slice.
- **Agile agreement**: The single import-electricity Agile tariff applying to the chosen meter for the whole analysis period, including its published half-hourly unit rates and its daily standing charge.
- **Analysis period**: The inclusive UK date range the customer asks about.
- **Half-hour consumption**: Recorded import electricity for one half-hour, in kWh, either a reported value (including zero) or missing.
- **Matched half-hour**: A half-hour with reported consumption and a published VAT-inclusive Agile unit rate covering its start.
- **Excluded half-hour**: Reported consumption with no published unit rate. It is shown in the **no published rate** summary and left out of the energy money.
- **Missing half-hour**: A half-hour in the period with no reported consumption value (distinct from reported zero). It is shown in the **missing readings** summary and left out of the energy money.
- **Period cost**: The VAT-inclusive historical energy charge, standing charge, period total, included kWh, and effective average unit rate for one meter, one Agile agreement, and one period.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A customer with one Agile import meter can read a VAT-inclusive period total, the energy charge, the standing charge, and the effective average unit rate for a chosen period of up to 12 months within one minute of the result appearing, without opening a half-hourly table.
- **SC-002**: For a prepared example that includes a negative unit rate and at least one unmatched half-hour, a reviewer following FR-005 to FR-011 reaches the same penny period total, the same excluded kWh, and the same displayed average unit rate as the product.
- **SC-003**: In every case where the chosen period overlaps more than one electricity agreement, the customer sees an explanation and no blended period total.
- **SC-004**: In a check with two accounts at different addresses and with both gas and electricity import on one account, a customer can select the intended electricity import meter using the address and the fuel label alone, without being given only an account number or a meter id.
- **SC-005**: For any period that contains at least one included day, the result shows the daily energy cost chart by default, allows switching to daily consumption, and the sum of daily energy cost across the period matches the stated energy charge to the penny; the headline period total matches that energy charge plus the stated standing charge to the penny.
- **SC-006**: In every observed wait on account, meter, or cost data, the customer sees an in-progress state until success or failure. Every failure states what failed and that they can try again, and none of those failures contain the access secret.

## Assumptions

- The customer is a household Octopus user looking back at their own import electricity, using access Octopus has given them for their own accounts. This slice does not create Octopus accounts or change tariff.
- "What did it actually cost?" means the historical cost of recorded consumption on the Agile rates and standing charge that applied at the time. It is not a forecast, not a quote, and not a copy of a bill PDF.
- Published rates are already VAT-inclusive at the domestic rate the supplier published. This product displays those amounts and does not recompute VAT.
- The effective average unit rate excludes standing charge, because a standing charge is not a price per kWh. The period total still includes standing charge, so the customer can see both the all-in money and the average unit rate.
- Money is rounded once, at the energy-charge total and at the standing-charge total, half away from zero to the nearest penny. Half-hours stay unrounded in pence so a long period does not drift by a penny per slot.
- A standing-charge change inside one Agile agreement is a price change, not a second agreement. A second agreement is a different tariff contract overlapping the period.
- The selectable daily chart defaults to cost because money is the primary question; consumption is the alternate view on the same dates. Month totals and the 16:00-19:00 peak remain a later slice.
- Gas meters and electricity export meters are shown so the customer can tell meters apart. Costing them is outside this slice.
- The default period stops at yesterday so it does not pretend tomorrow's unpublished Agile rates are already a cost.
- Account addresses and meter fuel labels are the ones the supplier holds for that customer. This product does not ask the customer to type a nickname.
