# Background loop regression

- PASS background_sky_daylight: 4 aspect ratios, forward/reverse wrap boundaries, +/-100000 world units.
- PASS background_mountains_far_daylight: 4 aspect ratios, forward/reverse wrap boundaries, +/-100000 world units.
- PASS background_mountains_mid_daylight: 4 aspect ratios, forward/reverse wrap boundaries, +/-100000 world units.
- PASS background_forest_daylight: 4 aspect ratios, forward/reverse wrap boundaries, +/-100000 world units.
- PASS actual daylight layer factory: no enlarged outline, duplicate tint veil or projected shadows.
- PASS daytime sky is fully opaque; sky/forest visual content reviewed separately.
- PASS mountain foothill alpha >= 240 across 623364 pixels below the ridge.

Coverage cases: 4160. Expected: 4160.
Result: PASS

