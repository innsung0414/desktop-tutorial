# JumpDash music

Render the active Ridgeline loops with Python and NumPy.

`python render_ridgeline.py ../../output/Ridgeline`

The earlier piano arrangement is archived as source below.

## Archived piano music reproduction

Requires Python with numpy, scipy and soundfile.
Run:
python render_piano_audio.py --samples SalamanderSamples --output ../../output/PianoAudio

The script downloads selected Salamander Grand Piano V3 v8 FLAC samples
from the primary repository when absent. They are by Alexander Holm, CC BY 3.0.
Source files and full license are in SalamanderSamples/.
The composition is an original 32-bar D-minor piano etude at 150 BPM.
For the quieter 16-bar title prelude at 75 BPM, run the same command with
--title. This writes music_piano_title.wav and leaves the ride track and coin sound intact.
The renderer also creates the independent short coin chime.
Generated review metadata and melody events are saved beside the WAV files.
Runtime assets live under Assets/Resources/JumpDashAudio/Custom/.
