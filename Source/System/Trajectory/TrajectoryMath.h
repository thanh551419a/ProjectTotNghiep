#pragma once
#include "../../Utils/ObjectData.h"
#include "../../Config/Match/TrajectoryConfig.h"
#include "../../Config/Match/TrajectoryData.h"
#include "../../ECSCore/States/ActionState.h"
#include "../../ECSCore/States/MatchState.h"
#include "../../ECSCore/Components/BallTrajectoryComponent.h"
#include "../../SimMath/Vec2.h"
#include "../../SimMath/Size.h"

class ComponentStorage;

using namespace TrajectoryConfig;

// =====================================================
// STRUCTS
// =====================================================

struct DetectionResult
{
    float distancePercent;  // khoảng cách = ? % chiều cao player
    float angle;            // góc local theo hướng nhìn mặt [-180°, +180°] (0° = trước mặt, +90° = đỉnh đầu)
};

struct ParabolaGeometry
{
    float a = 0.0f;
    float b = 0.0f;
    float c = 0.0f;
};

// =====================================================
// ENUM -> STRING
// =====================================================
const char* ActionStateToString(ActionState state);

// =====================================================
// TEAM HELPER
// =====================================================
Team GetEntityTeam1(Entity entity);

// =====================================================
// DETECT PLAYER <-> BALL & NET BODY REACH GATE
// =====================================================
DetectionResult DetectPlayerBall(const ObjectData* data, int characterIndex, int ballIndex, SimMath::Size PercentChange);
bool IsReachBlockedByNet(const SimMath::Vec2& originCenter, const SimMath::Vec2& ballCenter, Team entityTeam);

// =====================================================
// TRAJECTORY MATH (a, b, c & vận tốc bay của parabol)
// =====================================================
ParabolaGeometry BuildSpikeParabola(float rawMatrixA,
                                    const SpikeShotConfig& shotCfg,
                                    float atk,
                                    const SimMath::Vec2& ballPos,
                                    int direction);

float ComputeSpikeSpeed(float matrixV0,
                        const SpikeShotConfig& shotCfg,
                        float atk,
                        int direction);

BallTrajectoryComponent BuildSpikeTrajectory(const TrajectoryData& rawMatrixData,
                                             const SpikeShotConfig& shotCfg,
                                             float atk,
                                             const SimMath::Vec2& ballPos,
                                             int direction);

BallTrajectoryComponent BuildSupportTrajectory(const TrajectoryData& scaledPreset,
                                               TrajectoryBoost boost,
                                               float decreaseCPercent,
                                               float atk,
                                               const SimMath::Vec2& ballPos,
                                               int direction);

BallTrajectoryComponent BuildServeTrajectory(const SimMath::Vec2& ballPos,
                                             int direction);

float ComputeIncomingBallFlightSpeedKmh(const BallTrajectoryComponent* ballTrajectory,
                                        const SimMath::Vec2& ballPos);

BallTrajectoryComponent BuildGuardBreakShankTrajectory(const SimMath::Vec2& ballPos,
                                                       Team receiverTeam);

bool TrySolvePlayerSpikeAssistSweetSpot(const ComponentStorage& storage,
                                        float& outSweetBallCenterX,
                                        float& outSweetBallCenterY,
                                        float& outTargetPlayerX,
                                        int& outTicksToSweet);

float ComputeBumpAssistStandX(const ComponentStorage& storage,
                              Entity entity,
                              float fallbackLandingX);

float CalculateC(float v0, float decreaseCPercent = 0.0f);
float CalculateB(float a, float c, float x0, float y0, int direction, int isSpike);
SimMath::Vec2 CalculateLandingPoint(const SimMath::Vec2& startPos, BallTrajectoryComponent* trajectory, float groundY);
