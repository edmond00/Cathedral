# models/voice/

The speech model the minds read their texts in (`src/audio/voice/`). Not in git, like the rest of
`models/`; fetch it with

    bash tools/linux/fetch-assets.sh --voice      # Linux
    ./tools/voice/fetch_voice.ps1                 # Windows

Without it the game runs as before and the minds stay silent (`log.txt` says so on a line starting
`[voice]`).

| file | what |
|---|---|
| `en_US-libritts_r-medium.onnx` | Piper's libritts_r medium voice, 904 speakers, 22,050 Hz, as sherpa-onnx exports it |
| `en_US-libritts_r-medium.onnx.json` | Piper's config for it (read by nothing in the game; kept with the model) |
| `tokens.txt` | the phoneme table the model reads |
| `espeak-ng-data/` | the data espeak-ng, built into sherpa-onnx, turns text into phonemes with |
| `MODEL_CARD` | Piper's card: trained on LibriTTS-R (CC BY 4.0) |

Provenance and hashes are in `models/README.md`.
