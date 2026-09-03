# CRAB final demo script

This is a synthetic-demo presenter flow, not a production banking workflow.
Start the local stack, then run the readiness check in
[development setup](development-setup.md) before presenting.

## Recommended 8–10 minute flow

1. **Sign in as Relationship Manager.** Use `rm-demo` / `crab-rm-2026` and
   state that this is synthetic demo authentication.
2. **Show the workspace.** On Home, point out current follow-ups. Open the
   Customer Workspace for synthetic customer Nguyễn Văn An.
3. **Ground a CRM question.** In CRAB Assistant, use Browser dictation or type
   “Cho tôi xem Nguyễn Văn An.” Show CUS-001 in the context strip and CRM
   evidence in *What CRAB used*.
4. **Show speech is controlled.** The microphone fills an editable draft; the
   presenter presses Send. In Settings, Browser is the fast default, Gemini
   Live is the enhanced selected-device option, and Local Whisper is the local
   alternative. If a cloud/provider demo is unreliable, return to Browser.
5. **Attach a meeting note.** Select **+ → Attach document**, choose a
   synthetic PDF/TXT/Markdown note, and ask: “Compare this note with Nguyễn
   Văn An's CRM record.” Show separate CRM and Attachment provenance.
6. **Add approved guidance.** Ask: “Using approved insurance guidance and this
   note, what should I clarify next?” Show that Knowledge and Attachment are
   named separately.
7. **Optional audio proof.** Select **+ → Upload audio** with a synthetic M4A
   or WAV. After the transcript is ready, ask about it. The attachment remains
   active until removed; no upload is sent automatically as a chat message.
8. **Show an RM-controlled action.** Prepare an email or reminder proposal;
   make clear that sending/creation requires the RM’s explicit action.
9. **Prove authorization.** Sign out and enter the Intern account. Ask for a
   restricted opportunity. The attachment may be discussed, but it grants no
   MCP capability.
10. **Close on evidence.** Open `/evaluation`: the latest full `CRAB-EVAL-v1`
    observation is 25/26 and DemoCritical is 8/8. The 82.8% drafting figure is
    one historical internal single-user observation, not formal RM validation.

## Presenter safeguards

- Use only the repository’s synthetic CRM records, PDFs, and audio.
- Do not describe attachments as CRM facts or approved Knowledge.
- Do not claim production security, banking compliance, universal transcription
  accuracy, or cloud availability.
- Speech always produces editable text first; it never auto-sends.
- New Conversation and sign-out clear the process-local conversation and its
  attachment references.

## Fast fallback plan

If Gemini Live is unavailable, select Browser in Settings. If uploaded-audio
transcription is unavailable, continue with the document attachment path. The
core CRM, Knowledge, provenance, and authorization story remains intact.
