using UnityEngine;

/// <summary>
/// Shared content builder for PAWLSE rescue scenarios (Milo the stray dog and Luna the injured stray cat).
/// Used by both the Editor setup tool and the runtime auto-bootstrap fallback.
/// </summary>
public static class EncounterContentFactory
{
    public static void PopulateMiloData(AnimalData data, Sprite portraitSprite, AudioClip vocalizationClip)
    {
        if (data == null) return;

        data.animalId = "milo_dog";
        data.animalName = "Milo";
        data.species = AnimalSpecies.Dog;
        data.speciesSubtitle = "Stray Dog";
        data.portraitSprite = portraitSprite;
        data.vocalizationClip = vocalizationClip;
        data.encounterProfile = EncounterProfileType.StandardTrustBuilding;
        data.showWarningBanner = true;
        data.warningBannerText = "Warning! Aggressive stray animal ahead";
        data.usesTrustProgression = true;
        data.initialTrustState = TrustState.Fearful;
        data.rescueSuccessTitle = "RESCUE SUCCESSFUL!";
        data.rescueSuccessMessage = "Milo has been safely assisted and added to the PAWLSE shelter collection.";

        data.stages = new RescueStageData[]
        {
            // STAGE 1: OBSERVE
            new RescueStageData
            {
                stageType = RescueStageType.Observe,
                stageHeader = "RESCUE STEP 1: OBSERVE",
                behaviorCueSummary = "Growling • Backing away • Tense posture",
                promptText = "You encountered an unfamiliar dog. It is growling and backing away. What should you do first?",
                stageEntryReaction = AnimalReactionType.GrowlOrHiss,
                showTrustIndicator = true,
                choices = new RescueChoiceData[]
                {
                    new RescueChoiceData
                    {
                        choiceLabel = "A",
                        choiceText = "Run toward the dog.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.BackAway,
                        feedbackTitle = "Unsafe Approach!",
                        feedbackMessage = "Running toward a frightened dog feels threatening. Milo became more scared and backed away. Always pause at a safe distance first."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "B",
                        choiceText = "Stay at a safe distance and observe.",
                        isCorrect = true,
                        consumesTreat = false,
                        trustDelta = 1,
                        animalReaction = AnimalReactionType.ObserveCalmly,
                        feedbackTitle = "Great First Step!",
                        feedbackMessage = "Staying calm and keeping a safe distance gives Milo space so he feels less cornered. Now you can carefully read his body language."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "C",
                        choiceText = "Immediately try to pet the dog.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.BackAway,
                        feedbackTitle = "Too Close, Too Fast!",
                        feedbackMessage = "Reaching straight toward an unfamiliar growling dog can startle him and cause a defensive bite. Give him space and observe before acting."
                    }
                }
            },

            // STAGE 2: READ THE SIGNS
            new RescueStageData
            {
                stageType = RescueStageType.ReadTheSigns,
                stageHeader = "RESCUE STEP 2: READ THE SIGNS",
                behaviorCueSummary = "Tail tucked • Ears backward • Backing away",
                promptText = "Milo has his tail tucked, his ears positioned backward, and is backing away. What might Milo's behavior indicate?",
                stageEntryReaction = AnimalReactionType.GrowlOrHiss,
                showTrustIndicator = true,
                choices = new RescueChoiceData[]
                {
                    new RescueChoiceData
                    {
                        choiceLabel = "A",
                        choiceText = "The dog wants to play.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.GrowlOrHiss,
                        feedbackTitle = "Look Closer at All Signals",
                        feedbackMessage = "Playful dogs usually have relaxed, bouncy posture. Look at all of Milo's signals together: tucked tail, ears back, and backing away suggest discomfort, not play."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "B",
                        choiceText = "The dog may be frightened or uncomfortable.",
                        isCorrect = true,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.ObserveCalmly,
                        feedbackTitle = "Accurate Observation!",
                        feedbackMessage = "Milo may be frightened or uncomfortable. Dogs communicate through body language and context together. Give him space and avoid forcing interaction."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "C",
                        choiceText = "The dog wants to be chased.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.BackAway,
                        feedbackTitle = "Avoid Chasing!",
                        feedbackMessage = "Backing away while growling is a clear sign Milo wants more space. Chasing a scared animal increases panic and puts both of you in danger."
                    }
                }
            },

            // STAGE 3: GAIN TRUST
            new RescueStageData
            {
                stageType = RescueStageType.GainTrust,
                stageHeader = "RESCUE STEP 3: GAIN TRUST",
                behaviorCueSummary = "Watching carefully from a distance",
                promptText = "Milo is still keeping his distance. You have {treats} treat(s). What should you do?",
                stageEntryReaction = AnimalReactionType.ObserveCalmly,
                showTrustIndicator = true,
                choices = new RescueChoiceData[]
                {
                    new RescueChoiceData
                    {
                        choiceLabel = "A",
                        choiceText = "Throw the treat directly at Milo.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = -1,
                        animalReaction = AnimalReactionType.BackAway,
                        feedbackTitle = "That Startled Milo!",
                        feedbackMessage = "Throwing anything directly at a fearful dog can feel like an attack and cause him to retreat. Offer food gently without aiming at him."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "B",
                        choiceText = "Place or gently toss the treat where he can safely reach it.",
                        isCorrect = true,
                        consumesTreat = true,
                        trustDelta = 1,
                        animalReaction = AnimalReactionType.EatTreat,
                        playerAnimationTrigger = "GiveTreat",
                        feedbackTitle = "Respectful & Calm!",
                        feedbackMessage = "You placed a treat on the ground without crowding Milo. He cautiously stepped forward to eat it! Remember: treats help build comfort, not instant friendliness.",
                        noTreatFeedbackMessage = "You have 0 treats right now, so you gently keep your hands low and give Milo calm space instead of forcing contact. Treats are helpful tools, but respecting space always comes first!"
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "C",
                        choiceText = "Hold the treat close to his face.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = -1,
                        animalReaction = AnimalReactionType.GrowlOrHiss,
                        feedbackTitle = "Too Intrusive!",
                        feedbackMessage = "Pushing your hand near an unfamiliar dog's face can make him feel trapped—even with a treat. Let him choose whether to approach on his own."
                    }
                }
            },

            // STAGE 4: BE PATIENT
            new RescueStageData
            {
                stageType = RescueStageType.BePatient,
                stageHeader = "RESCUE STEP 4: BE PATIENT",
                behaviorCueSummary = "Finished treat • Still keeping distance",
                promptText = "Milo has eaten the treat, but he is not approaching you. What should you do?",
                stageEntryReaction = AnimalReactionType.ObserveCalmly,
                showTrustIndicator = true,
                choices = new RescueChoiceData[]
                {
                    new RescueChoiceData
                    {
                        choiceLabel = "A",
                        choiceText = "Grab Milo immediately.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = -1,
                        animalReaction = AnimalReactionType.BackAway,
                        feedbackTitle = "Never Grab Suddenly!",
                        feedbackMessage = "Grabbing an unfamiliar dog destroys any comfort you built and can cause panic or biting. Building trust takes patience."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "B",
                        choiceText = "Move closer and try to touch him.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = -1,
                        animalReaction = AnimalReactionType.GrowlOrHiss,
                        feedbackTitle = "Don't Rush Contact!",
                        feedbackMessage = "Eating a treat does not mean a stray dog is ready to be touched. Moving in too soon made Milo tense up again."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "C",
                        choiceText = "Remain calm and allow him more time.",
                        isCorrect = true,
                        consumesTreat = false,
                        trustDelta = 1,
                        animalReaction = AnimalReactionType.Relax,
                        playerAnimationTrigger = "Wait",
                        feedbackTitle = "Patience Pays Off!",
                        feedbackMessage = "By staying calm and giving Milo time, his posture gradually loosened. Even as he becomes more comfortable, keep respecting his personal space."
                    }
                }
            },

            // STAGE 5: HELP SAFELY
            new RescueStageData
            {
                stageType = RescueStageType.HelpSafely,
                stageHeader = "RESCUE STEP 5: HELP SAFELY",
                behaviorCueSummary = "Calmer posture • Still an unfamiliar stray",
                promptText = "Milo is calmer now, but he is still an unfamiliar stray dog. What is the most responsible next action?",
                stageEntryReaction = AnimalReactionType.Relax,
                showTrustIndicator = true,
                choices = new RescueChoiceData[]
                {
                    new RescueChoiceData
                    {
                        choiceLabel = "A",
                        choiceText = "Immediately pick up Milo.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.BackAway,
                        feedbackTitle = "Too Risky to Lift!",
                        feedbackMessage = "Even a calmer stray dog may panic if lifted by a stranger, and he could have hidden injuries. Leave handling to trained rescuers."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "B",
                        choiceText = "Continue approaching until you can touch him.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.GrowlOrHiss,
                        feedbackTitle = "Respect His Boundaries!",
                        feedbackMessage = "A comfort gauge never guarantees a stray animal is safe to handle. Keep a safe distance and get qualified help."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "C",
                        choiceText = "Contact a trained rescuer or appropriate animal welfare organization.",
                        isCorrect = true,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.RescueAssisted,
                        playerAnimationTrigger = "CallRescue",
                        feedbackTitle = "Responsible Rescue Hero!",
                        feedbackMessage = "You contacted trained animal welfare rescuers who can safely transport Milo, check his health, and care for him at the PAWLSE shelter!"
                    }
                }
            }
        };
    }

    public static void PopulateLunaData(AnimalData data, Sprite portraitSprite = null, AudioClip vocalizationClip = null)
    {
        if (data == null) return;

        data.animalId = "luna_cat";
        data.animalName = "Luna";
        data.species = AnimalSpecies.Cat;
        data.speciesSubtitle = "Injured Stray Cat";
        data.portraitSprite = portraitSprite;
        data.vocalizationClip = vocalizationClip;
        data.encounterProfile = EncounterProfileType.InjuredOrHighlyDefensive;
        data.showWarningBanner = true;
        data.warningBannerText = "Warning! Injured & highly defensive stray animal ahead";
        data.usesTrustProgression = false;
        data.initialTrustState = TrustState.Fearful;
        data.rescueSuccessTitle = "RESCUE SUCCESSFUL!";
        data.rescueSuccessMessage = "Luna has been safely assisted by trained rescuers and added to the PAWLSE shelter collection.";

        data.stages = new RescueStageData[]
        {
            new RescueStageData
            {
                stageType = RescueStageType.Observe,
                stageHeader = "RESCUE STEP 1: OBSERVE",
                behaviorCueSummary = "Hiding under bench • Flattened ears • Hissing • Injured",
                promptText = "You spot Luna, a stray cat hiding under a bench with flattened ears. She is hissing and appears injured. What should you do first?",
                stageEntryReaction = AnimalReactionType.GrowlOrHiss,
                showTrustIndicator = false,
                choices = new RescueChoiceData[]
                {
                    new RescueChoiceData
                    {
                        choiceLabel = "A",
                        choiceText = "Reach under the bench to grab Luna.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.BackAway,
                        feedbackTitle = "Do Not Reach In!",
                        feedbackMessage = "Reaching into a hiding space traps a frightened, injured cat and risks painful bites, scratches, or worsening her injury."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "B",
                        choiceText = "Maintain a safe distance and avoid crowding the bench.",
                        isCorrect = true,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.ObserveCalmly,
                        feedbackTitle = "Safe & Calm Choice!",
                        feedbackMessage = "Keeping distance prevents Luna from panicking or bolting while injured. Let's evaluate her body language carefully."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "C",
                        choiceText = "Try to lure her out with treats right away.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.GrowlOrHiss,
                        feedbackTitle = "Treats Aren't Right Here",
                        feedbackMessage = "When an animal appears injured and severely distressed, do not attempt treat-based trust building. Observe from a safe distance first."
                    }
                }
            },

            new RescueStageData
            {
                stageType = RescueStageType.ReadTheSigns,
                stageHeader = "RESCUE STEP 2: READ THE SIGNS",
                behaviorCueSummary = "Flattened ears • Hissing • Crouching tightly • Favoring paw",
                promptText = "Luna has flattened ears, is hissing continuously, and appears hurt. What do these combined signs tell you?",
                stageEntryReaction = AnimalReactionType.GrowlOrHiss,
                showTrustIndicator = false,
                choices = new RescueChoiceData[]
                {
                    new RescueChoiceData
                    {
                        choiceLabel = "A",
                        choiceText = "She just wants attention and to be carried.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.GrowlOrHiss,
                        feedbackTitle = "Warning Signals!",
                        feedbackMessage = "Flattened ears, hissing, and hiding tightly are strong defensive warnings—especially when combined with possible pain."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "B",
                        choiceText = "She is severely distressed and possibly injured—do not attempt to handle her.",
                        isCorrect = true,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.ObserveCalmly,
                        feedbackTitle = "Well Recognized!",
                        feedbackMessage = "Injured or highly defensive animals should NOT be approached for trust-building. Seeking trained professional assistance is the safest path."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "C",
                        choiceText = "She is playful and hiding for fun.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.BackAway,
                        feedbackTitle = "Check the Whole Context",
                        feedbackMessage = "Hiding with flattened ears, hissing, and an apparent injury signals fear and pain, not play."
                    }
                }
            },

            new RescueStageData
            {
                stageType = RescueStageType.HelpSafely,
                stageHeader = "RESCUE STEP 3: HELP SAFELY",
                behaviorCueSummary = "Special Care Needed: Injured & severely distressed",
                promptText = "Because Luna appears injured and highly defensive, what is the most responsible way to help her?",
                stageEntryReaction = AnimalReactionType.ObserveCalmly,
                showTrustIndicator = false,
                choices = new RescueChoiceData[]
                {
                    new RescueChoiceData
                    {
                        choiceLabel = "A",
                        choiceText = "Pick her up quickly and carry her yourself.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.GrowlOrHiss,
                        feedbackTitle = "Unsafe Handling!",
                        feedbackMessage = "Attempting to grab or carry an injured stray cat can worsen her injury and put you at high risk of bites or scratches."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "B",
                        choiceText = "Contact trained rescuers and wait calmly at a safe distance for assistance.",
                        isCorrect = true,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.RescueAssisted,
                        playerAnimationTrigger = "CallRescue",
                        feedbackTitle = "Expert Rescue Decision!",
                        feedbackMessage = "Trained rescuers bring humane carriers and veterinary knowledge to help injured, frightened cats safely without causing extra harm."
                    },
                    new RescueChoiceData
                    {
                        choiceLabel = "C",
                        choiceText = "Poke under the bench to make her come out.",
                        isCorrect = false,
                        consumesTreat = false,
                        trustDelta = 0,
                        animalReaction = AnimalReactionType.BackAway,
                        feedbackTitle = "Avoid Scaring Her Out!",
                        feedbackMessage = "Forcing an injured cat out of shelter may drive her into traffic or make her injury worse. Always wait calmly for trained help."
                    }
                }
            }
        };
    }
}
