// TWBWeather.hlsl
// The weather as every shader may feel it (docs/Design/Sky_And_Weather.md § 3, 4):
// DayNightCycle.cs says it once a frame. Outside a match nothing is said, all of
// it is 0, and whatever asks here behaves as if there were no weather at all.
//
// Include before TWBSavannahLook.hlsl: the gusts that run through its grass and
// trees are the weather's then.

#ifndef TWB_WEATHER_INCLUDED
#define TWB_WEATHER_INCLUDED

float4 _TWBWind;        // xy: where it blows to (length 1), z: how hard (1: as the plants were made for), w: 1 while there is weather
float4 _TWBWindWalk;    // xy: how far the gusts have come at 7.5 m a second and force 1, metres
float4 _TWBWeather;     // x: rain, y: snow, z: how wet everything is, w: how much of a night it is; 0..1 each
float4 _TWBDaylight;    // rgb: the light on open ground now against the hour the maps were painted at, w: 1 while it is told

#define TWBS_WIND_DIR(own) (_TWBWind.w > 0.5 ? _TWBWind.xy : (own).xy)
#define TWBS_GUST_WALK(dir, time, speed) (_TWBWind.w > 0.5 ? _TWBWindWalk.xy * ((speed) / 7.5) : (dir) * ((time) * (speed)))
#define TWBS_GUST_FORCE (_TWBWind.w > 0.5 ? _TWBWind.z : 1.0)

// For what is painted with its light already on it (mist, steam, far water): what of that light there is now.
#define TWBS_DAYLIGHT (_TWBDaylight.w > 0.5 ? half3(_TWBDaylight.rgb) : half3(1.0h, 1.0h, 1.0h))

// What rain does to a colour: earth and leaves go darker, stone less.
half3 TWBS_Wetted(half3 albedo, half drinks)
{
    return albedo * (1.0h - half(_TWBWeather.z) * drinks);
}

#endif
