# ADR 0008: Separate live speech and uploaded-audio providers

## Status

Accepted — Day 12 final speech pass

## Decision

At Day 12, CRAB modeled live microphone dictation and the then-future
uploaded-audio transcription as separate provider choices.

Live dictation supports browser `SpeechRecognition` for near-real-time interim
and final text, Gemini Live for selected-microphone multilingual streaming, and
local multilingual Whisper as the private/offline alternative. Browser language
selection maps to `vi-VN` or `en-US`; Gemini Live and Whisper keep `auto`,
`vi`, and `en`.

Uploaded audio was planned to support Gemini Transcribe (`gemini-3.5-transcribe`)
and Local Whisper through a narrow backend seam. Day 13 implemented that seam
as temporary conversation attachments with provenance; it remains explicitly
separate from RAG.

Provider selection is a harmless browser UI preference. Audio and transcripts
are not persisted by the speech path. Regardless of provider, speech produces
editable composer text and never sends an Assistant request automatically.

## Rationale

Browser recognition is more responsive for interactive dictation but may use an
online browser service and cannot be assumed to route an arbitrary selected
microphone in every browser. Gemini Live streams selected-device PCM directly
to Gemini using a short-lived constrained-session token minted by CRAB; the API
key and microphone audio remain outside the CRAB browser/API channel. Whisper
provides a truthful local fallback but is slower on CPU. Uploaded audio has a different lifecycle and privacy boundary,
so it must not be hidden inside the live microphone abstraction.

## Consequences

- The microphone popup stays compact: device, language, meter, and recording mode.
- Provider choice belongs in Settings and is availability-aware.
- Interim recognition replaces interim state rather than appending duplicates.
- Day 13 temporary audio attachments choose Gemini Transcribe or Whisper
  without changing the live dictation lifecycle.
- Gemini smoke verification is explicit and excluded from deterministic tests.
