// TWBResourceWeather.hlsl
// Rain, snow, dust and ash on a resource node and on the ground it stands on
// (docs/Design/Art_Direction.md § 6.7). A weather is a second set of colours,
// and for every texel the moment it gets there, so that one number brings it
// in: snow settles on the tops first, then on the ledges, then in the folds.

#ifndef TWB_RESOURCE_WEATHER_INCLUDED
#define TWB_RESOURCE_WEATHER_INCLUDED

// Over all nodes at once, set by ResourceNodeVisual.WeatherShare: 0 = every map clear, 1 = as the map's row says.
float _TWBNodeWeatherShare;

// How far the weather has come where it arrives at `order` (1 first, 0 last), for an amount from 0 to 1.
half Arrived(half order, half amount)
{
    return smoothstep(0.0h, 0.35h, order - 1.0h + amount * 1.35h);
}

#endif
