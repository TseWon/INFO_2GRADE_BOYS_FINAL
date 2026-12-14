# Character Animation Quality Audit — 2026-12-14

## Verified environment

- Unity 6000.4.8f1, Built-in Render Pipeline
- Blender 5.2.2 LTS
- Unity compilation: passed
- Unity Console after validation: 0 errors, 0 warnings
- Active scene restored to `Assets/Scene/SoloScene3.unity`

## Soldier animations

| Animation | Status | Score | Finding |
|---|---:|---:|---|
| Idle | usable | 3.5/5 | Stable stance and valid Humanoid retarget; secondary motion is subtle. |
| Walk | needs motion review | 2.5/5 | Valid state, but the representative pose differs only slightly from Idle; full-cycle foot contact still needs video review. |
| Run | usable with review | 3/5 | Distinct forward compression, but full-cycle foot contact still needs video review. |
| Document Idle | improved | 4/5 | Miller's clipboard is now 0.290 m in front of the chest. Elbows bend forward/outward without the previous rearward shoulder pull. |
| Document Inspect | partial | 3.5/5 | State activates correctly; direct pose capture exists. A complete transition video is still required. |
| Look Around | usable with review | 3/5 | State activates and returns to a neutral pose; movement remains deliberately subtle. |

### Soldier fix applied

`SoldierAnimationDriver.SetHandIK` previously placed elbow hints behind Miller. The hint now sits in front of and outside the rib cage. The clipboard remains in front using Miller's actual scene forward axis.

## PROJECT NULL animations

| Animation | Current score | Decision |
|---|---:|---|
| Idle | 4/5 | Keep current. Loop closes exactly and deformation is stable. |
| Walk | 2.5/5 | Do not replace yet. Current measured foot slide: thin 0.08038, massive 0.09551. |
| Run | 2.5/5 | Do not replace yet. Current measured foot slide: thin 0.14807, massive 0.15949. |
| Attack | 2/5 | Needs rework. Flower-arm deformation stretches under the current rig. |
| Vent Crawl | 2/5 | Needs rework. Pose is not low enough and slide is high (0.27363 / 0.31166). |
| Roar | 2.5/5 | Needs rework. Threat silhouette reads, but head/arm deformation is unstable. |
| Stagger | 2.5/5 | Needs rework. Impact reads, but recovery/deformation needs improvement. |

## HQ comparison candidate

- Created separately: `Assets/Blender/ProjectNullMonsterRig/ProjectNullMonster_AnimationHQ.blend`
- Exported separately: `Assets/Animations/ProjectNullMonster/HQFBX/`
- Original blend and current Animator clips were not replaced.
- Direct-bone HQ animation removes full-chain IK pulling and closes Attack/Roar/Stagger start/end deltas to zero.
- HQ Walk/Run/Vent Crawl produced worse measured foot slide, so those candidates were rejected and were not linked to the game controller.
- HQ Attack still exposes flower-arm skin-weight stretching. It was not adopted.

## Meshy availability

- Connected and available.
- Balance checked: 4,650 credits total (2,900 monthly + 1,750 permanent).
- Preset animation: 3 credits/action.
- Text-to-motion: 3 credits Swift or 10 credits Prime, plus 3 credits to apply.
- PROJECT NULL does not have a Meshy rig task ID and is a nonstandard Generic creature. Re-rigging would cost at least 5 additional credits and may replace the custom skeleton, so no credits were spent during this audit.

## Visual evidence

- Current three-view contact sheets: `Assets/Verification/AnimationQualityAudit/Current/ContactSheets/`
- Unity Humanoid raw captures: `Assets/Verification/AnimationQualityAudit/Current/SoldiersUnity/`
- Corrected Miller in-scene capture: `Assets/Verification/AnimationQualityAudit/Current/SoldiersInScene/MillerDocument/`
- Current PROJECT NULL raw captures: `Assets/Verification/AnimationQualityAudit/Current/ProjectNull/`
- HQ comparison captures: `Assets/Verification/AnimationQualityAudit/HQ/ProjectNull/`
- Metrics: `Assets/Verification/AnimationQualityAudit/Current/animation_metrics.json` and `Assets/Verification/AnimationQualityAudit/HQ/animation_metrics.json`

## Remaining validation

1. Record full-cycle and loop videos for all 13 animations.
2. Rebuild PROJECT NULL Attack and Vent Crawl after correcting flower-arm skin weights and vent dimensions.
3. Validate Soldier Walk/Run foot contact against actual NPC movement speed in the game scene.

