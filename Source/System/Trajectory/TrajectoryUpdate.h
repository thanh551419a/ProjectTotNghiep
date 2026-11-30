#pragma once
#include "TrajectoryMath.h"
#include "../../ECSCore/ComponentStorage/ComponentStorage.h"
#include "../../Config/Match/TrajectoryData.h"

// Cập nhật landingX dựa trên trajectory hiện tại của bóng.
// Dùng lại ở nhiều nơi: sau khi update trajectory, hoặc khi
// character/AI cần biết bóng sẽ rơi ở đâu.
void UpdateLandingX(ComponentStorage* componentStorage);

// Áp quỹ đạo bóng đã giải sẵn cho sự kiện chạm bóng thực tế (còn đúng 3 tham số):
// Cập nhật LastBallContactPos, LastBallAction, LastSpikeContactHeight (nếu là nhóm Spike),
// gán BallTrajectoryComponent, tính lại landingX và xét kích hoạt Slow-Motion khi JumpSpike chạm bóng.
void ApplyBallHitTrajectory(ActionState action,
                            const BallTrajectoryComponent& resolvedTraj,
                            ComponentStorage* componentStorage);
