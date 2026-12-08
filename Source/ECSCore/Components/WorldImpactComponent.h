#pragma once

struct WorldImpactComponent
{
    float pendingDx         = 0.0f;
    float pendingDy         = 0.0f;
    int   assistRemainTicks = 0;
    int   assistMoveDir     = 0;
    int   assistActive      = 0; // 0 or 1 (int for clean SimSchema serialization)
};
