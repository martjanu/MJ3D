// The Wildwood's wind (2026-10-29, the user's choice): how far a vertex of a tree or a plant sways, by its height over
// the ground. Trunks stand still up to 1.5 m (logs and stumps don't move) and lean more the higher they go; with
// _WIND_FLEX (leaves, needles, grass, reeds, ferns) the low growth bends too and the leaves flutter.
// _AshvaleWind (set by FoliageWind / WildwoodWeather): x, y = the wind's direction on the ground (x, z), z = strength,
// w = how gusty. Everything is reckoned in world space; the height is measured from the object's own foot (2026-11-10:
// the Wildwood stands on hills now). A static-batched mesh has no foot of its own (its matrix is the identity), so
// there the height is the world's, as before: those forests stand at y = 0.
#ifndef ASHVALE_WIND_INCLUDED
#define ASHVALE_WIND_INCLUDED

float4 _AshvaleWind;

float3 AshvaleWindOffset(float3 positionWS, float footY)
{
    float h = max(positionWS.y - footY, 0.0);
    float amp = 0.022 * max(h - 1.5, 0.0);
    #if defined(_WIND_FLEX)
        amp += 0.06 * saturate(h / 1.2) * (1.0 - saturate((h - 1.2) / 1.0));
    #endif
    float t = _Time.y;
    float phase = dot(positionWS.xz, float2(0.071, 0.053));          // slow across the ground: a tree sways as one
    float sway = sin(t * 1.3 + phase) * 0.6 + sin(t * 2.9 + phase * 1.7) * 0.25 + 0.35;
    float gust = 1.0 + _AshvaleWind.w * saturate(sin(t * 0.37 + phase * 0.3));
    float3 offset = float3(_AshvaleWind.x, 0.0, _AshvaleWind.y) * (sway * amp * _AshvaleWind.z * gust);
    #if defined(_WIND_FLEX)
        offset.xz += float2(sin(t * 6.1 + positionWS.x * 2.3), cos(t * 5.3 + positionWS.z * 2.1)) * (0.012 * saturate(h) * _AshvaleWind.z);
    #endif
    return offset;
}

float3 AshvaleWindObject(float3 positionOS)
{
    float3 ws = TransformObjectToWorld(positionOS);
    float footY = TransformObjectToWorld(float3(0.0, 0.0, 0.0)).y;
    return TransformWorldToObject(ws + AshvaleWindOffset(ws, footY));
}

#endif
