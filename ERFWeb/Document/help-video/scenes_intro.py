PACED = True

# One introduction for every employee: what ERS is, what you get, how a report moves, what each role does and the
# paper still needed. Slides only: new staff do not know the app screens yet. Narration spells the name "E R S" so
# the voice reads the letters; slides show "ERS".
SLIDES = {
    "goal": {"title": "The goal: reimbursed without delay", "marker": "check", "tone": "green", "lines": [
        "File online, anytime, from your phone or computer",
        "Approvers are alerted by text and email right away",
        "Finance sees your report the moment it is approved",
        "No report waiting on a desk for a signature",
    ]},
    "open": {"title": "Where to open ERS", "tone": "navy", "marker": "check", "lines": [
        "In Chrome or Edge",
        "On your computer or your phone",
        "No app to install",
        "Sign in with the account from your administrator",
    ]},
    "get": {"title": "What you get", "marker": "check", "tone": "green", "lines": [
        "File anytime, from anywhere",
        "Receipt photos with your phone camera",
        "Lines filled from CRM and your rates",
        "A checklist before you file",
        "Text and email at every step",
        "The R47 generated, ready to print",
    ]},
    "journey": {"title": "The journey of a report", "flow": [
        ("Employee", "Files the report\nwith receipts", "navy"),
        ("Level 1", "Reviews\nand approves", "brass"),
        ("Level 2", "Final approval\nwhen needed", "brass"),
        ("Finance", "Credits you once\nfully approved", "green"),
        ("You", "Reimbursed\nwithout delay", "green"),
    ], "note": "An Expense Verifier checks a line when Finance asks, and every Gas or Vehicle emergency line."},
    "employee": {"title": "Employee: file your report", "tone": "navy", "lines": [
        "Create the report and pick its type",
        "Add each expense as a separate line",
        "Fill client visits from CRM",
        "Upload a photo of every receipt",
        "Check the Before you file list",
        "File it: your Level 1 is told at once",
    ]},
    "signatory": {"title": "Signatories: approve the report", "tone": "brass", "lines": [
        "Open it from the Approvals page",
        "Check each line beside its receipt",
        "Level 1 may lower an amount, with a reason",
        "Approve, or Return with what to fix",
        "Approve promptly: the employee is waiting",
        "Final approval sends it to Finance",
    ]},
    "verifier": {"title": "Expense Verifier: check the facts", "tone": "teal", "lines": [
        "Checks a line when Finance asks",
        "And every Gas or Vehicle emergency line",
        "Picks up the request",
        "Records the finding for Finance",
    ]},
    "finance": {"title": "Finance: credit, then monitor", "tone": "green", "lines": [
        "Credits your reimbursement once fully approved",
        "Receives your signed R47 and original receipts",
        "Records them received, or what is missing",
        "Clears the report once the paper is complete",
        "Also approves signatures and watches budgets",
    ]},
    "admin": {"title": "System Administrator: set up ERS", "tone": "slate", "lines": [
        "Sets up accounts and roles",
        "Decides who signs for whom",
        "Keeps the rates and rules up to date",
        "Fixes a wrong signatory or rate",
    ]},
    "paper": {"title": "Your paper is still needed", "tone": "amber", "marker": "number", "alert_last": True,
              "art": "r47", "lines": [
        "Print your R47, sign it, and have your manager sign it",
        "Submit it to Finance with all your original receipts",
        "Uploaded photos do not replace the originals",
        "Finance marks them received and clears your report",
        "Finance strictly monitors this step",
    ]},
    "help": {"title": "Need help?", "dots": ["brass", "brass", "navy", "green"], "lines": [
        "Help page: questions for every step",
        "Your role: watch its video on the Help page",
        "ERS questions or problems: Report a problem, at the top of any page",
        "Receipts and reimbursements: contact Finance",
    ]},
}

SCENES = [
    ("title", "Reimbursed without delay",
     "Welcome to the Expense Report System, or E R S, the company's online expense report system. "
     "In the next few minutes you will see what E R S is, what you get from it, how a report moves from you to your "
     "approvers and Finance, what each role does, and what you still submit on paper."),
    ("slide:goal", "The goal", [
        "E R S has one goal: to get your expenses reimbursed and credited to you without delay.",
        "You file online, anytime, from your phone or computer.",
        "Your approvers are alerted by text and email right away.",
        "Finance sees your report the moment it is approved.",
        "No report waits on a desk for a signature.",
    ], {"hold": 2.0}),
    ("slide:open", "Where to open ERS", [
        "Here is where to open E R S.",
        "It runs in Chrome or Edge.",
        "On your computer or your phone.",
        "There is no app to install.",
        "Sign in with the account from your administrator.",
    ], {"hold": 2.0}),
    ("slide:get", "What you get", [
        "Here is what you get.",
        "You can file anytime, from anywhere.",
        "Take receipt photos with your phone camera.",
        "Fill lines from your CRM activities and your rates.",
        "Use the Before you file checklist, so reports are not returned for missing items.",
        "Get a text and an email at every step.",
        "And the R47 is generated for you, ready to print.",
    ], {"hold": 2.0}),
    ("slide:journey", "The journey of a report", [
        "Here is the whole journey.",
        "The employee files the report with the receipts attached.",
        "The Level 1 signatory reviews and approves it.",
        "When the report needs it, the Level 2 signatory gives the final approval.",
        "Once the report is fully approved, Finance credits your reimbursement. It does not wait for the paper.",
        "So you are reimbursed, without delay. Your signed R47 and original receipts follow, and Finance monitors them.",
        "When Finance doubts a line, and for every Gas or Vehicle emergency purchase line, an Expense Verifier checks the facts. "
        "At each step, the next person is told by text message and email.",
    ], {"hold": 3.0}),
    ("slide:employee", "Employee", [
        "Let's start with the employee.",
        "Create a new report, and choose Reimbursement, or Liquidation of Cash Advance when you received money before your trip.",
        "Record each expense as a separate line: the date, the category, and the amount. E R S applies your rates.",
        "For a client visit, pick the activity from CRM, and the line is filled in for you.",
        "Scan or photograph every receipt and upload it. Keep the originals: you will hand them to Finance.",
        "The Before you file checklist shows anything still missing, and when Finance credits your report if it is approved in time.",
        "Then file the report. Your Level 1 signatory is told at once, and you get a text and an email when it is approved or returned.",
    ], {"hold": 3.0}),
    ("slide:signatory", "Signatories", [
        "Next, the signatories.",
        "Reports routed to you appear on the Approvals page.",
        "You check each line beside its receipt, comparing the date, the receipt number and the amount, without paper.",
        "The Level 1 signatory can lower a line amount with a reason, which the employee sees.",
        "Approve when the report is correct, or Return it with what must be fixed.",
        "Approve promptly: every day a report waits is a day the employee waits for their money.",
        "After the final approval, the report goes straight to Finance.",
    ], {"hold": 3.0}),
    ("slide:verifier", "Expense Verifier", [
        "The Expense Verifier checks the facts.",
        "When Finance doubts a line, the verifier checks it.",
        "Every Gas or Vehicle emergency purchase line is checked too.",
        "The verifier picks up the request.",
        "And records the finding: Verified, Verified with note, or Not verified. Finance is told at once.",
    ], {"hold": 3.0}),
    ("slide:finance", "Finance", [
        "Then Finance.",
        "Once a report is fully approved, Finance credits your reimbursement without delay.",
        "Finance then receives your signed R47 and your original receipts.",
        "Finance records them as received, or as incomplete with what is missing.",
        "When the paper is complete, Finance clears the report. Finance monitors every report until it is cleared.",
        "Finance also approves signatures and watches the meal claims, summaries and budgets.",
    ], {"hold": 3.0}),
    ("slide:admin", "System Administrator", [
        "And the System Administrator.",
        "The administrator sets up the accounts and roles.",
        "Decides who signs for whom.",
        "And keeps the rates and the workflow rules up to date.",
        "If your signatory or rate looks wrong, the administrator can fix it.",
    ], {"hold": 3.0}),
    ("slide:paper", "Your paper is still needed", [
        "E R S moves filing and approval online, but your paper is still needed.",
        "After your report is filed, print the R47, sign it, and have your manager sign it too.",
        "Submit it to Finance together with all your original receipts.",
        "The photos you upload help your approvers check your lines, but they do not replace the original receipts.",
        "Finance marks your receipts received in E R S, and clears your report.",
        "Your reimbursement is credited once the report is approved, but Finance strictly monitors this step, "
        "so submit your signed R47 and original receipts on time for every report.",
    ], {"hold": 3.0}),
    ("slide:help", "Need help?", [
        "Remember why E R S is here: so your reimbursements are credited without delay. "
        "File on time, keep your receipts, and submit them to Finance.",
        "The Help page has questions for every step.",
        "Next, watch the video for your role on the Help page.",
        "For help with E R S, select Report a problem at the top of any page. It sends I M S a picture of the page, "
        "and their answer comes back by text and email.",
        "For receipts and reimbursements, contact Finance.",
    ], {"hold": 2.0}),
    ("end", "Reimbursed without delay", "Thank you for watching."),
]
