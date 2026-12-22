SCENES = [
    ("title", "How to file an expense report",
     "This video explains how to file an expense report in ERFWeb, from creating the report to submitting it for approval."),
    ("02-dashboard.jpg", "Sign in and open the Dashboard",
     "Open ERFWeb in Chrome or Edge, and sign in with the username and password provided by your administrator. "
     "The Dashboard shows your drafts, the reports awaiting approval, and any report returned to you. "
     "To begin, select New report at the top right of the screen."),
    ("03-new-report.jpg", "Step 1: Create the report",
     "First, select the report type. Select Reimbursement when the company owes you the full amount. "
     "Select Liquidation of Cash Advance when you received money before your trip. "
     "Then set the Report period: enter From and To, or select a shortcut such as Last week. "
     "ERFWeb fills in the purpose, which you may edit."),
    ("03c-new-report-department.jpg", "Step 1: Create the report",
     "If you work for more than one department, and your administrator has allowed it, choose the Department this report is for. "
     "The approvers of that department will sign it. If you do not see this field, the report goes to your own department."),
    ("03d-new-report-vismin.jpg", "VISMIN report: send a copy of the R47",
     "If you see the VISMIN report switch, your administrator allows you to send a copy of your report. "
     "Turn it on for a report from the Visayas or Mindanao area. Then, under Send the R47 copy to, search and pick one to ten people. "
     "When your report is fully approved, they receive a text message and an email with the R47 attached. "
     "It is only a copy; your approvers stay the same."),
    ("03b-new-report-type.jpg", "Step 1: Create the report",
     "When the details are correct, select Create report."),
    ("04-editor.jpg", "Your draft report",
     "The report is now saved as a draft. You may return and edit it at any time until you file it. "
     "The ERF reference number is assigned only when the report is filed."),
    ("06-line-categories.jpg", "Step 2: Add expense lines",
     "Next, record each expense as a separate line. Select Add expense line. "
     "Enter the date of the expense, which must fall within the report period. Then select the category."),
    ("07-meals.jpg", "Meals",
     "For meals, select each meal you took on that date. ERFWeb fills in the amount from your approved rates. "
     "Enter the Location, and add the colleagues who were with you under Work with. Then select Add line. "
     "Each meal may be claimed only once per day."),
    ("08-line-added.jpg", "After Add line",
     "The window remains open for the next expense. Select Go to for the following day, or Stay on to remain on the same date. "
     "If the next expense belongs to the same visit, select Same visit, other expense."),
    ("09-transport.jpg", "Transportation",
     "For transportation, select the Transportation category. Under Fare legs, select the mode, such as Grab, "
     "and enter the origin, the destination, and the fare. Select Use as amount, and then Add line."),
    ("20-toll.jpg", "Toll",
     "For toll fees, select Toll and enter the Location; a Toll line needs it. "
     "Under Toll legs, add one leg for each toll trip. Select the Expressway, then the Entry and the Exit. "
     "When the route is in the toll matrix, the Toll is filled in, with a notice in red. "
     "If your statement of account shows a different toll, enter that amount instead. "
     "Then enter the trip's own Invoice or OR number."),
    ("20b-toll-return.jpg", "Toll: the way back",
     "For the trip back, select Return trip. A new leg is added with the Entry and the Exit swapped and the same toll. "
     "Enter its own receipt number. Leave the Invoice or OR number of the line empty, and do not use one number for two trips. "
     "Swap turns a trip around, and Add leg starts a different trip. The Amount follows the total of the tolls."),
    ("20c-toll-r47.jpg", "Toll on the R47",
     "On the R47, each toll trip prints as its own row in the TOLL column, with its own receipt number."),
    ("21-lodging.jpg", "Lodging",
     "For hotel stays, select Lodging. Enter the amount per night and the number of nights. "
     "The amount per night cannot exceed your allowed lodging rate. "
     "A Lodging line requires the official receipt from the hotel. Select Upload in the yellow notice to attach it first."),
    ("22-gas-reason.jpg", "Gas",
     "For fuel for your company-issued vehicle, select Gas. Select the reason for the trip from the list."),
    ("23-gas.jpg", "Gas",
     "Then enter the vehicle model and the plate number. ERFWeb builds the particulars from these details. "
     "If you hold a fleet card, only the reasons on the list are accepted."),
    ("24-vehicle.jpg", "Vehicle emergency",
     "For an urgent repair or purchase for your company-issued vehicle, select Vehicle emergency. "
     "Select the reason, such as a battery replacement, and enter the vehicle model and plate number."),
    ("25-representation.jpg", "Representation",
     "For meals with clients, select Representation. "
     "This category requires the food or meal receipt to be uploaded before the line can be added."),
    ("26-sponsorship.jpg", "Sponsorship",
     "For sponsorships, select Sponsorship. Attach the approved Activity Request Form first."),
    ("27-demo.jpg", "Demo",
     "For product demonstrations, select Demo. Attach the ISO-registered attendance sheet, form R94, first. "
     "Until the required document is attached, the Add line button remains unavailable."),
    ("28-others.jpg", "Others",
     "Use Others for a work expense that does not fit any other category, such as a courier fee. "
     "Describe the expense clearly in Particulars. No document is required."),
    ("10-same-visit.jpg", "Same visit, other expense",
     "When you select Same visit, other expense, the date, Location, Work with and service details are kept. "
     "In this example, the Location remains CALMC. Select the new category, enter the particulars, and enter the amount."),
    ("09b-crm-pick.jpg", "From CRM",
     "If the expense relates to a client visit or service call recorded in the CRM, select From CRM before entering any details. "
     "Choose the day, select each activity the expense covers, and then select Use activity. "
     "An activity marked Already claimed is already included in another report."),
    ("09c-crm-filled.jpg", "Line filled from CRM",
     "ERFWeb fills in the date, the client as the Location, and the service details. "
     "The linked activity appears as a tag. Remove the tag if you prefer to enter the line manually. You must still enter the amount."),
    ("09d-or-vat-service.jpg", "Invoice / OR no., VAT and Service details",
     "If you have an official receipt, enter its number in Invoice or OR number. The VAT amount can be entered only after the receipt number. "
     "Under Service details, enter the instrument, serial number, service number and remarks. These are filled in automatically when you use From CRM."),
    ("11-lines.jpg", "Review your lines",
     "Your lines appear in the Expense lines card, grouped by date and location, in the order they are printed on the R47. "
     "Select the pencil icon to edit a line, or the X icon to remove it."),
    ("05-cash-advance.jpg", "Step 3: Record the cash advance (Liquidation only)",
     "For a liquidation, record the cash advance you received. Under Cash advance received, select Add advance. "
     "Enter the date, the amount, the reference document, such as a check voucher, and its number. "
     "Then select Add advance, and Done."),
    ("11b-totals.jpg", "Totals",
     "The top of the report shows the total expenses, the cash advance, and to whom the balance is due."),
    ("13-receipts.jpg", "Step 4: Attach receipts",
     "Scan or photograph every receipt, and upload it in the Receipts card. "
     "Select the document type, then drop the file here, or tap to choose it. "
     "Keep the original receipts, as Finance still requires them."),
    ("12-checklist.jpg", "Step 5: Check and send the report",
     "Before filing, review the Before you file checklist and resolve any item that is not checked. The signature item is optional. "
     "The checklist also shows the day Finance credits your report, if your approvers fully approve it by the cutoff."),
    ("14-file-confirm.jpg", "Step 5: Check and send the report",
     "When you are ready, select File report. ERFWeb displays the total and the approver. "
     "Select File report to submit it. Once filed, the expenses can no longer be changed."),
    ("15-my-reports.jpg", "After filing",
     "Your reports are listed under My reports. A filed report shows its ERF reference number and the status For Approval. "
     "ERFWeb notifies you by text message and email when the report is approved or returned."),
    ("15b-next-credit.jpg", "After filing: when Finance credits it",
     "Finance credits approved reports once a week. The Next Finance credit card on your Dashboard shows the cutoff and the credit day: "
     "a report fully approved by the cutoff is credited on that week's credit day; approved later, the week after. "
     "Select See schedule to see the next weeks. In a week with a holiday, Finance may set an earlier cutoff, and the card shows its note."),
    ("16-report-problem.jpg", "Getting help: Report a problem",
     "If something does not work, or you are not sure what to do, contact IMS from inside ERFWeb. "
     "On the page where the problem is, select Report a problem, the speech bubble at the top of the page. "
     "ERFWeb takes a picture of the page."),
    ("17-contact-ims.jpg", "Contact IMS",
     "The Contact IMS window opens with that picture attached. Choose what the concern is about, enter a short subject, "
     "and describe what happened. If it concerns one of your reports, select it under Report."),
    ("17b-contact-ims-shots.jpg", "Screenshots",
     "You can attach up to three pictures. Select Add image, or paste a screenshot with Control V. "
     "The pictures go only to IMS by email and are not kept in ERFWeb, so check that they show nothing private. "
     "Then select Send to IMS."),
    ("18-concerns.jpg", "Follow your concern",
     "IMS receives your concern by text message and email. Your concerns are listed under Concerns in the menu. "
     "Open one to read the replies from IMS and to add more details. You are notified by text message and email when IMS replies."),
    ("end", "Thank you",
     "This concludes the guide. For complete details, please refer to the ERFWeb Employee Filing Guide."),
]
