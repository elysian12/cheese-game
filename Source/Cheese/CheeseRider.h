#pragma once

#include "CoreMinimal.h"
#include "GameFramework/Character.h"
#include "GameFramework/GameModeBase.h"
#include "GameFramework/HUD.h"
#include "CheeseTuning.h"
#include "CheeseRider.generated.h"

class UStaticMeshComponent;

/** Mouse on a cheese wheel. Rolls by itself; the player leans, brakes, sprints and jumps. */
UCLASS()
class ACheeseRider : public ACharacter
{
	GENERATED_BODY()

public:
	ACheeseRider();
	virtual void BeginPlay() override;
	virtual void Tick(float Dt) override;

	CheeseTune::FBalance Balance;
	float RunTime = 0.f;
	int32 Falls = 0;
	bool bFinished = false;

private:
	void Respawn();
	void UpdateVisuals(float Dt);

	UPROPERTY() TObjectPtr<USceneComponent> LeanPivot;
	UPROPERTY() TObjectPtr<UStaticMeshComponent> Wheel;
	UPROPERTY() TObjectPtr<UStaticMeshComponent> Mouse;

	FVector SpawnPoint = FVector::ZeroVector;
	float SpawnYaw = 0.f;
	float WheelAngle = 0.f;
	float SinceGrounded = 1.f;
	float SinceJumpPressed = 1.f;
	float ToppleTime = -1.f; // negative while riding
};

UCLASS()
class ACheeseHUD : public AHUD
{
	GENERATED_BODY()

public:
	virtual void DrawHUD() override;
};

UCLASS()
class ACheeseGameMode : public AGameModeBase
{
	GENERATED_BODY()

public:
	ACheeseGameMode();
};
