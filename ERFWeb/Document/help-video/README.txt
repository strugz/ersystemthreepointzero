ERFWeb Help videos: how to rebuild them
=======================================

The Help page (/help) plays the videos in Frontend/erfweb-client/public/help/ and jumps to the start
times in Frontend/erfweb-client/src/features/help/topics.ts. This folder builds them from screenshots
of the live site plus a narration read by Microsoft's online voices.

  name       scenes               video file                   chapters                  shown to
  filing     scenes.py            erfweb-filing-guide.mp4      chapters.json             everyone
  approving  scenes_approving.py  erfweb-approving-guide.mp4   chapters_approving.json   Level 1 and Level 2
  finance    scenes_finance.py    erfweb-finance-guide.mp4     chapters_finance.json     Finance
  verifier   scenes_verifier.py   erfweb-verifier-guide.mp4    chapters_verifier.json    Expense Verifier
  admin      scenes_admin.py      erfweb-admin-guide.mp4       chapters_admin.json       System Administrator
  intro      scenes_intro.py      erfweb-intro-guide.mp4       chapters_intro.json       everyone (first tab)

The intro video is slides only, with no app screens (new staff would not recognise them): a scene
keyed "slide:<name>" draws SLIDES[<name>] from its scenes file (a title plus "lines", or a "flow" of boxes with an
optional "note"), plus the title and end cards. Its scenes file sets PACED = True, which builds it differently
(main_paced in build.py): scenes crossfade, a slide's narration is a list of pieces (an optional first piece over
the title alone, then one per item) so each item appears as it is spoken while earlier ones dim, and a scene may
take a fourth item {"hold": seconds after the narration}. A thin progress bar runs along the bottom. It uses the
app's Ledger palette (ROLES, TONES in build.py); a slide spec may set tone, marker (dot, check, number), dots (a
role or tone per line; "Role: text" lines show the role in its colour), alert_last and art ("r47"). The narration
spells the app name "E R S" so the voice reads the letters.
Delete out\<name>\*.mp3 when narration changes (paced scenes use <scene>_<piece>.mp3 for slide pieces).
Its HD copy is also kept as Document/ERS Introduction.mp4 for training sessions; copy it again after a
rebuild.

Orientation video (orientation/, not on the Help page): Document/ERS Orientation.mp4 narrates the ERS
Orientation slide deck in the deck's own look. orientation/deck/ is a copy of the deck's files (deck.json,
deck.css, slides/*.html; copy them again when the deck changes), narration.py holds one piece per slide item,
render.js draws a slide at any moment of an item's entrance, frames.mjs screenshots it frame by frame in a
headless Chrome or Edge (Node 22+), and make_video.py adds the voice, joins the slides with transitions and
writes the video. From orientation/: python make_video.py --stills (one picture per slide in out/stills, to
check the layout), then python make_video.py. Delete out\voice\<slide>_*.mp3 when that slide's narration changes.
Background music: music.py writes an upbeat 112 bpm track from synthesized tones and drums (no licence needed); set MUSIC to an audio file to
use your own (repeated with 4 s crossfades, no echo added). The current video uses a stock track the user
supplied, "Uplifting and Inspiring Background Music For Videos & Presentations.mp3" (kept outside the repo). It sits at -21 LUFS and ducks under the voice (MUSIC_LUFS in make_video.py).
The video opens with a 9.6-second animated title (intro.html, animated by intro() in render.js; INTRO in
make_video.py), music only: the app's Ledger E logo (AppErsMark.vue) builds bar by bar, then the ERS wordmark,
line, title and role colours; then it fades into the cover slide. The deck's slides carry the logo (cover-logo above the
cover title, corner-logo top right on the others; deck.css); render.js glides it from the opening to the cover
and, as the cover ends, into the corner, so it never fades between two places.
python make_video.py --music-only mixes it again over out/narrated.mp4 without redrawing frames.

Process video (process/, not on the Help page): Document/ERS Process.mp4 follows one made-up report from
filing to clearing with an animated cast, one person per role (Employee, Level 1, Level 2, Expense Verifier,
Finance), plus side stories (return and re-file, a lowered amount, verification of a Gas line, Finance follow
up). characters.js draws each person as an SVG and characters.css animates them (idle, walk, wave, talk,
approve, return, notify, give); characters.html shows the cast with those moves. scenes.js is the storyboard
and holds the narration ("E R S" spelled for the voice; panel rows come in with the piece in their "beat");
stage.js and stage.css draw a scene as a 1920x1080 frame; storyboard.html shows every scene with its narration
(open it in Chrome or Edge; the app's preview pane does not run its scripts). player.js draws any moment of a
scene (items arrive with their narration, the report and money travel along the hand-over arrows, the logo
glides from the opening to the cover, to the corner, and back on the closing scene) and reuses the orientation
opening (../orientation/intro.html). Every frame is drawn, because the characters keep moving, so a full build
takes a while. From process/: python make_video.py --stills (scene starts and ends plus the logo handovers in
out/stills), then python make_video.py with MUSIC set to the stock track above; --music-only remixes.
Voice clips are cached in out/voice by their text, so a changed piece is read again on its own.

Files
  scenes*.py     one entry per scene: (screenshot file, caption, narration text), in play order
  redact.py      blur boxes per screenshot (names, initials, approver, ERF no., CRM client, serial no.);
                 approving shots start with a-
  build.py       makes the voice clips, frames and the final video, and writes the chapters file
  chapters*.json start time (seconds) of every scene in the last build

Not in git (they hold real names): shots/, shots_redacted/, out/.

Needs: Python 3 with Pillow and edge-tts (pip install --user pillow edge-tts), ffmpeg and ffprobe
on PATH (or set FFMPEG / FFPROBE), Windows Segoe UI fonts, internet for the voice.
The narration text is sent to Microsoft's speech service; keep it generic (no names or data).

Steps
  1. Put the screenshots (800x450 from the built-in browser: filing at a 1024x576 viewport,
     approving at 1200x675) in shots/ with the file names used in the scenes file.
  2. Check redact.py covers every name, initial, approver, ERF no., client and serial no. on
     screen; adjust the boxes and look at shots_redacted/ before building.
  3. python redact.py
  4. python build.py filing   or   python build.py approving
     (delete that video's out\*.mp3 first when the narration text changed; approving uses out\approving)
     It writes the video straight into the SPA's public/help folder and updates the chapters file.
     Then python build.py <name> --hd makes the 1920x1080 download copy (<video>-hd.mp4) from the same
     voice clips (out\<name>\hd holds its frames); it leaves the chapters file alone.
  5. Copy the new start times from the chapters file into src/features/help/topics.ts, and raise the
     ?v= number of that video (and of its hd copy, with its size) in HELP_VIDEOS there so browsers fetch the
     new file, not a cached copy.
     A url in HELP_VIDEOS may also be a full https:// URL (file server or CDN) instead of the SPA file.
  6. Bump the SPA version and deploy as usual (README "Versions" rule).

Sharp screenshots (1920x1080; every video uses them since 2026-11-26)
  The built-in browser pane only returns 800x450 screenshots, which look soft in full screen. capture.mjs
  drives a separate Chrome instead (Node 22+, no packages):
    chrome.exe --remote-debugging-port=9222 --remote-debugging-address=127.0.0.1
               --user-data-dir=<scratch folder> https://ersystemthreepointzero.onrender.com/
  Sign in there yourself, then: node capture.mjs nav <url>, click "<button text>", shot shots\<name>.png ...
  Save the shots as .jpg (quality 93) in shots/. redact.py keeps every box in 800x450 space and scales it to
  the picture, so read box positions off an 800x450 preview. Close that Chrome when done.

Voice: en-US-AndrewNeural, rate -8%. Video: 1280x720 at 5 fps (H.264 CRF 30), mono AAC 32 kbps;
about 5.0 MB for the 9:24 filing video, 3.0 MB for the 6:06 approving video and 2.0 MB for the 3:56 Finance video and 1.2 MB for the 2:31 Expense Verifier video, 6.2 MB for the 11:19 System Administrator video, 2.4 MB for the 6:26 intro. Keep them small:
users on slow or mobile links download only what they play.
HD copy (the HD switch under the Help player, fetched only when picked): 1920x1080 at 5 fps (H.264 CRF 22), mono
AAC 96 kbps; 17.3 MB filing, 10.2 MB approving, 6.7 MB Finance and
4.1 MB Expense Verifier, 21.4 MB System Administrator and 6.6 MB intro.

Test data for the approving video (2026-11-24, kept for the Expense Verifier and Finance videos):
ERF-2026-000005 (approved), -000006 (waiting Level 2), -000007 (waiting Level 1), purpose "TEST ...
will be deleted", claimant ALEXANDER H ANCLOTE, Level 1 Frederick T. Galicha, Level 2 Richard B. Garces.
The Finance video (2026-11-26, f- shots, Finance account Rosemarie Asuncion) recorded ERF-2026-000005's receipts
as received and opened one verification request on its Parking line for the Expense Verifier video; it is not cleared.
The Expense Verifier video (2026-11-26, v- shots, verifier account Donna Rose C. Parducho) picked that request up and
recorded it as Verified, so the request is closed and Finance can clear ERF-2026-000005.
The sharp re-shoot (2026-11-26) opened a second request, as Finance, on its Transportation line (SUCAT - NICHOLS,
285.00) and recorded it as Verified with note; both requests on ERF-2026-000005 are closed.
The sharp Finance re-shoot (2026-11-26) changed nothing: its dialogs were filled and cancelled. The Under
verification scene was dropped (no open request); the verification scene's narration covers it.
The sharp approving re-shoot (2026-11-26, Level 1 Frederick, Level 2 Richard) cancelled every dialog, but
Richard approved ERF-2026-000006 for the Final approval scene, so -000006 is now approved and waits for receipts
in the Finance queue; -000007 still waits for Level 1.
The sharp filing re-shoot (2026-11-26) used a TEST draft as Loid M Copino (Liquidation, Nov 9-13, 2026) and, for
the two From CRM shots, a TEST draft as ALEXANDER H ANCLOTE (Nov 16-20); both drafts were deleted afterwards, the
File report dialog was cancelled, and nothing was filed or sent. The receipt is a made-up image marked as test data.
The System Administrator video (2026-11-26, ad- shots, account admin) only filled forms and cancelled them; nothing
was saved. Password fields were left empty. The user page shown is ALEXANDER H ANCLOTE's (blurred).
Contact IMS scenes (2026-12-03, ERS 0.30.0): filing shots 16-18 as test.employee, admin shots ad-37b and ad-43 to ad-45
as admin. One real TEST concern was sent, SUP-2026-000003 ("TEST - Total shows 0.00 after adding a line"), so its
SMS and email went to the Contact IMS recipients, and the admin's TEST reply went to test.employee; it was left Open.
Its Report field was cleared before sending (the picker bug fixed in SPA 0.30.1); shot 17 still shows a report picked.
Toll legs scenes (2026-12-21, ERS 0.46.0, taken on the local SPA at localhost:5173 against the live API): filing shots
20 (toll leg with the matrix toll and the red SOA notice), 20b (Return trip) and 20c (the R47 rows, rendered from the
report's PDF with PyMuPDF and placed on a 1920x1080 frame) as test.employee on a TEST draft ("Client visits (Help video
sample)", NLEX Balintawak to Sta. Rita and back, OR-10021 and OR-10024) that was deleted afterwards; nothing was filed
or sent. Admin shots ad-23b (Toll gates) and ad-23c (Toll rates) only opened the tabs. Every voice clip was made
again, so all filing and admin chapter times moved a little; the topics in topics.ts were remapped scene by scene.
The Rules card shows the real recipient names and the Open list a real sender, both blurred in redact.py. Delete the
concern afterwards with Database/maintenance/delete_support_concerns.sql (target reference, SUP-2026-000003).
The intro's Need help? slide now names Report a problem; Document/ERS Introduction.mp4 was copied again.
Credit schedule scenes (2026-12-22, ERS 0.48.0, live site, dark theme): filing shots 12 (checklist) and 14 (File report
dialog, cancelled) on test.employee's existing draft ERF-2026-000042 (left a draft, nothing filed), new 15b (Dashboard
Next Finance credit card, See schedule open); admin shot ad-29 (Rules, Finance rules card, nothing saved); new Finance
shot f-14 as the Test Finance account (Credit schedule page with a sample Christmas Day holiday week typed in and not saved; the
live schedule stayed unsaved, Tuesday 12:00 cutoff from the old Rules page). Narration names no weekday, since Finance
sets it. Filing clips from 29, Finance clips from 6, admin clip 32 and the intro's employee slide were read again;
topics.ts start times were remapped scene by scene.
VISMIN copy scenes (2026-12-22, ERS 0.49.0): filing shots 03, 03b and 03c re-taken with the Report period box, new 03d
(VISMIN report, Send the R47 copy to); new admin shots ad-37c and ad-37d (Rules, VISMIN copy card and its Department
filter). All were taken on the local SPA against a small fake API with made-up people, so nothing was saved or sent and
the names need no blur (only the email domain in ad-37d is blurred). Filing clip 02 was read again and clip 04 is new;
admin clips 39 and 40 are new, and later clips were renumbered, not read again.
