#include "CheeseRider.h"

#include "Camera/CameraComponent.h"
#include "Components/CapsuleComponent.h"
#include "Components/StaticMeshComponent.h"
#include "Engine/Canvas.h"
#include "Engine/Engine.h"
#include "Engine/StaticMesh.h"
#include "Engine/StaticMeshActor.h"
#include "GameFramework/CharacterMovementComponent.h"
#include "GameFramework/PlayerController.h"
#include "GameFramework/SpringArmComponent.h"
#include "InputCoreTypes.h"
#include "Kismet/GameplayStatics.h"
#include "Modules/ModuleManager.h"
#include "UObject/ConstructorHelpers.h"

IMPLEMENT_PRIMARY_GAME_MODULE(FDefaultGameModuleImpl, Cheese, "Cheese");

using namespace CheeseTune;

ACheeseRider::ACheeseRider()
{
	PrimaryActorTick.bCanEverTick = true;
	bUseControllerRotationYaw = false;
	GetCapsuleComponent()->InitCapsuleSize(WheelRadius, WheelRadius); // a sphere, so it rolls off edges

	UCharacterMovementComponent* Move = GetCharacterMovement();
	Move->GravityScale = GravityScale;
	Move->MaxWalkSpeed = CruiseSpeed;
	Move->MaxAcceleration = 1400.f;
	Move->BrakingDecelerationWalking = 700.f;
	Move->GroundFriction = 5.f;
	Move->AirControl = 0.6f;
	Move->MaxStepHeight = 15.f;
	Move->bOrientRotationToMovement = false;

	// Pivot sits at the ground contact, so leaning tips the whole stack.
	LeanPivot = CreateDefaultSubobject<USceneComponent>(TEXT("LeanPivot"));
	LeanPivot->SetupAttachment(RootComponent);
	LeanPivot->SetRelativeLocation(FVector(0, 0, -WheelRadius));

	static ConstructorHelpers::FObjectFinder<UStaticMesh> WheelMesh(TEXT("/Game/Cheese/SM_Cheese.SM_Cheese"));
	Wheel = CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Wheel"));
	Wheel->SetupAttachment(LeanPivot);
	Wheel->SetRelativeLocation(FVector(0, 0, WheelRadius));
	Wheel->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	Wheel->SetStaticMesh(WheelMesh.Object);

	static ConstructorHelpers::FObjectFinder<UStaticMesh> MouseMesh(TEXT("/Game/Cheese/SM_Mouse.SM_Mouse"));
	Mouse = CreateDefaultSubobject<UStaticMeshComponent>(TEXT("Mouse"));
	Mouse->SetupAttachment(LeanPivot);
	Mouse->SetCollisionEnabled(ECollisionEnabled::NoCollision);
	Mouse->SetStaticMesh(MouseMesh.Object);

	USpringArmComponent* Arm = CreateDefaultSubobject<USpringArmComponent>(TEXT("Arm"));
	Arm->SetupAttachment(RootComponent);
	Arm->SetRelativeLocationAndRotation(FVector(0, 0, 90), FRotator(-18, 0, 0));
	Arm->TargetArmLength = 520.f;
	Arm->bDoCollisionTest = false;
	Arm->bEnableCameraLag = Arm->bEnableCameraRotationLag = true;
	Arm->CameraLagSpeed = 9.f;
	Arm->CameraRotationLagSpeed = 5.f;
	UCameraComponent* Cam = CreateDefaultSubobject<UCameraComponent>(TEXT("Cam"));
	Cam->SetupAttachment(Arm);
	Cam->SetFieldOfView(85.f);
}

void ACheeseRider::BeginPlay()
{
	Super::BeginPlay();
	SpawnPoint = GetActorLocation();
	SpawnYaw = GetActorRotation().Yaw;
}

void ACheeseRider::Tick(float Dt)
{
	Super::Tick(Dt);
	APlayerController* PC = Cast<APlayerController>(GetController());
	if (!PC) return;

	// ponytail: keys polled directly; move to Enhanced Input assets when rebinding is needed
	if (PC->WasInputKeyJustPressed(EKeys::R) || PC->WasInputKeyJustPressed(EKeys::Gamepad_Special_Right))
	{
		UGameplayStatics::OpenLevel(this, FName(*UGameplayStatics::GetCurrentLevelName(this)));
		return;
	}
	auto Down = [PC](const FKey& A, const FKey& B) { return PC->IsInputKeyDown(A) || PC->IsInputKeyDown(B); };
	float Steer = (Down(EKeys::D, EKeys::Right) ? 1.f : 0.f) - (Down(EKeys::A, EKeys::Left) ? 1.f : 0.f);
	const float Stick = PC->GetInputAnalogKeyState(EKeys::Gamepad_LeftX);
	if (FMath::Abs(Stick) > 0.15f) Steer = Stick;
	const bool bSprint = Down(EKeys::W, EKeys::Up) || PC->IsInputKeyDown(EKeys::Gamepad_RightTrigger);
	const bool bBrake = Down(EKeys::S, EKeys::Down) || PC->IsInputKeyDown(EKeys::Gamepad_LeftTrigger);
	const bool bJumpKey = PC->WasInputKeyJustPressed(EKeys::SpaceBar) || PC->WasInputKeyJustPressed(EKeys::Gamepad_FaceButton_Bottom);

	UCharacterMovementComponent* Move = GetCharacterMovement();
	if (bFinished)
	{
		UpdateVisuals(Dt);
		return;
	}
	RunTime += Dt;

	if (ToppleTime >= 0.f)
	{
		ToppleTime += Dt;
		Balance.Lean = FMath::FInterpTo(Balance.Lean, FMath::Sign(Balance.Lean) * UE_HALF_PI, Dt, 9.f);
		UpdateVisuals(Dt);
		if (ToppleTime > 0.8f) Respawn();
		return;
	}
	if (GetActorLocation().Z < SpawnPoint.Z - 1200.f)
	{
		Respawn();
		return;
	}

	const bool bGrounded = Move->IsMovingOnGround();
	SinceGrounded = bGrounded ? 0.f : SinceGrounded + Dt;
	SinceJumpPressed = bJumpKey ? 0.f : SinceJumpPressed + Dt;

	if (bGrounded)
	{
		Move->MaxWalkSpeed = bSprint ? SprintSpeed : bBrake ? BrakeSpeed : CruiseSpeed;
		const AStaticMeshActor* Floor = Cast<AStaticMeshActor>(Move->CurrentFloor.HitResult.GetActor());
		if (Floor && Floor->ActorHasTag(TEXT("Checkpoint")))
		{
			const UStaticMesh* FloorMesh = Floor->GetStaticMeshComponent()->GetStaticMesh();
			const float Back = FloorMesh->GetBoundingBox().Max.X - 200.f;
			SpawnPoint = Floor->GetActorLocation() - Floor->GetActorForwardVector() * Back + FVector(0, 0, WheelRadius + 10.f);
			SpawnYaw = Floor->GetActorRotation().Yaw;
		}
		else if (Floor && Floor->ActorHasTag(TEXT("Finish")))
		{
			bFinished = true;
			Balance = FBalance();
			return;
		}
	}

	if (!Balance.Step(Steer, GetVelocity().Size2D(), FMath::Min(Dt, 1.f / 30.f)))
	{
		ToppleTime = 0.f;
		return;
	}
	AddActorWorldRotation(FRotator(0, FMath::RadiansToDegrees(Balance.Lean * TurnPerLean * Dt), 0));
	AddMovementInput(GetActorForwardVector());

	// Jump is buffered, and still allowed just after leaving an edge.
	if (SinceJumpPressed < 0.12f && SinceGrounded < 0.12f)
	{
		LaunchCharacter(FVector(0, 0, JumpSpeed), false, true);
		SinceJumpPressed = SinceGrounded = 1.f;
	}
	UpdateVisuals(Dt);
}

void ACheeseRider::Respawn()
{
	++Falls;
	Balance = FBalance();
	ToppleTime = -1.f;
	SinceJumpPressed = 1.f;
	GetCharacterMovement()->StopMovementImmediately();
	SetActorLocationAndRotation(SpawnPoint, FRotator(0, SpawnYaw, 0), false, nullptr, ETeleportType::TeleportPhysics);
	UpdateVisuals(0.f);
}

void ACheeseRider::UpdateVisuals(float Dt)
{
	const float Forward = FVector::DotProduct(GetVelocity(), GetActorForwardVector());
	WheelAngle = FMath::Fmod(WheelAngle + Forward / WheelRadius * Dt, UE_TWO_PI); // rolls without slipping
	LeanPivot->SetRelativeRotation(FQuat(FVector::ForwardVector, -Balance.Lean));
	Wheel->SetRelativeRotation(FQuat(FVector::RightVector, WheelAngle));

	// The mouse stays upright-ish against the lean and bobs as the wheel turns under it.
	const float Bob = FMath::Abs(FMath::Sin(WheelAngle * 2.f)) * 2.5f * FMath::Clamp(Forward / CruiseSpeed, 0.f, 1.5f);
	Mouse->SetRelativeLocation(FVector(0, 0, WheelRadius * 2.f - 1.5f + Bob));
	Mouse->SetRelativeRotation(FQuat(FVector::ForwardVector, Balance.Lean * 0.6f));
}

void ACheeseHUD::DrawHUD()
{
	Super::DrawHUD();
	const ACheeseRider* Rider = Cast<ACheeseRider>(GetOwningPawn());
	if (!Rider || !Canvas) return;

	UFont* Font = GEngine->GetLargeFont();
	const float S = Canvas->ClipY / 720.f, CX = Canvas->ClipX / 2.f;
	const FLinearColor Shade(0, 0, 0, 0.55f);
	auto Centered = [&](const FString& Text, float Y, float Scale)
	{
		float W = 0, H = 0;
		GetTextSize(Text, W, H, Font, Scale * S);
		DrawRect(Shade, CX - W / 2 - 12 * S, Y - 6 * S, W + 24 * S, H + 12 * S);
		DrawText(Text, FLinearColor::White, CX - W / 2, Y, Font, Scale * S);
	};

	Centered(FString::Printf(TEXT("%.1f s    Falls: %d"), Rider->RunTime, Rider->Falls), 20 * S, 1.2f);
	if (Rider->bFinished)
	{
		Centered(TEXT("You made it!  Press R to ride again"), Canvas->ClipY * 0.4f, 2.f);
		return;
	}
	if (Rider->RunTime < 8.f)
	{
		Centered(TEXT("A / D lean and steer    W faster    S slower    Space jump    R restart"), Canvas->ClipY * 0.2f, 1.2f);
	}

	// Balance bar: marker reaching either end means you topple.
	const float Half = 140 * S, Y = Canvas->ClipY - 50 * S;
	const float T = FMath::Clamp(Rider->Balance.Lean / ToppleLean, -1.f, 1.f);
	DrawRect(Shade, CX - Half, Y, Half * 2, 14 * S);
	DrawRect(FLinearColor::White, CX - S, Y, 2 * S, 14 * S);
	DrawRect(FMath::Lerp(FLinearColor(1.f, .75f, .1f), FLinearColor(1.f, .05f, .02f), FMath::Abs(T)),
		CX + T * Half - 6 * S, Y - 5 * S, 12 * S, 24 * S);
}

ACheeseGameMode::ACheeseGameMode()
{
	DefaultPawnClass = ACheeseRider::StaticClass();
	HUDClass = ACheeseHUD::StaticClass();
}
