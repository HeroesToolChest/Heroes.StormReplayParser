namespace Heroes.StormReplayParser.MpqFiles;

internal static class ReplayGameEvents
{
    // there are 16 game loops in a second
    private const long TicksPerGameLoop = TimeSpan.TicksPerSecond / 16;

    // on average, an event is 12 to 15 bytes, so this is rarely too small and doesn't leave much unused
    private const int EstimatedBytesPerEvent = 12;

    public static string FileName { get; } = "replay.game.events";

    public static void Parse(StormReplay replay, ReadOnlySpan<byte> source, bool shouldKeepGameEvents)
    {
        BitReader bitReader = new(source, EndianType.BigEndian);

        uint ticksElapsed = 0;
        StormGameEventType? lastGameEventType = null;
        StormPlayer? lastGameEventPlayer = null;
        StormGameEventDataCache dataCache = new();

        if (shouldKeepGameEvents)
            replay.GameEventsInternal.EnsureCapacity(source.Length / EstimatedBytesPerEvent);

        while (bitReader.Index < bitReader.Length)
        {
            ticksElapsed += bitReader.ReadBits(6 + ((int)bitReader.ReadBits(2) << 3));

            // time
            TimeSpan timeStamp = new(ticksElapsed * TicksPerGameLoop);

            int playerIndex = (int)bitReader.ReadBits(5);

            // player
            StormPlayer? player = null;
            if (playerIndex != 16)
            {
                player = replay.ClientListByUserID[playerIndex];
            }

            // type
            StormGameEventType gameEventType = (StormGameEventType)bitReader.ReadBits(7);

            lastGameEventType = gameEventType;
            lastGameEventPlayer = player;

            if (!shouldKeepGameEvents && TrySkipGameEvent(replay, ref bitReader, player, timeStamp, gameEventType))
            {
                bitReader.AlignToByte();
                continue;
            }

            StormGameEvent gameEvent;

            switch (gameEventType)
            {
                case StormGameEventType.SStartGameEvent:
                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, null);
                    break;
                case StormGameEventType.SUserFinishedLoadingSyncEvent:
                case StormGameEventType.SSaveGameDoneEvent:
                case StormGameEventType.SLoadGameDoneEvent:
                case StormGameEventType.STriggerSkippedEvent:
                case StormGameEventType.STriggerAbortMissionEvent:
                case StormGameEventType.STriggerMovieStartedEvent:
                case StormGameEventType.STriggerMovieFinishedEvent:
                case StormGameEventType.STriggerGameCreditsFinishedEvent:
                case StormGameEventType.STriggerProfilerLoggingFinishedEvent:
                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(new StormDataStructure<StormGameEventData>(0)));
                    break;
                case StormGameEventType.SUserOptionsEvent:
                    StormDataStructure<StormGameEventData> structure = new(14)
                    {
                        [0] = dataCache.Get(bitReader.ReadBoolean()), // m_gameFullyDownloaded
                        [1] = dataCache.Get(bitReader.ReadBoolean()), // m_developmentCheatsEnabled
                        [2] = dataCache.Get(bitReader.ReadBoolean()), // m_testCheatsEnabled
                        [3] = dataCache.Get(bitReader.ReadBoolean()), // m_multiplayerCheatsEnabled
                        [4] = dataCache.Get(bitReader.ReadBoolean()), // m_syncChecksummingEnabled
                        [5] = dataCache.Get(bitReader.ReadBoolean()), // m_isMapToMapTransition
                        [6] = dataCache.Get(bitReader.ReadBoolean()), // m_debugPauseEnabled
                        [7] = dataCache.Get(bitReader.ReadBoolean()), // m_useGalaxyAsserts
                        [8] = dataCache.Get(bitReader.ReadBoolean()), // m_platformMac
                        [9] = dataCache.Get(bitReader.ReadBoolean()), // m_cameraFollow
                        [10] = dataCache.Get(bitReader.ReadBits(32)), // m_baseBuildNum
                        [11] = dataCache.Get(bitReader.ReadBits(32)), // m_buildNum
                        [12] = dataCache.Get(bitReader.ReadBits(32)), // m_versionFlags
                        [13] = new StormGameEventData(bitReader.ReadBlobAsString(9)), // m_hotkeyProfile
                    };

                    if (player is not null)
                        player.IsPlatformMac = structure[8]!.Boolean!.Value;

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));

                    break;
                case StormGameEventType.SBankFileEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = new StormGameEventData(bitReader.ReadBlobAsString(7)), // m_name
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SBankSectionEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = new StormGameEventData(bitReader.ReadBlobAsString(6)), // m_name
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SBankKeyEvent:
                    structure = new StormDataStructure<StormGameEventData>(3)
                    {
                        [0] = new StormGameEventData(bitReader.ReadBlobAsString(6)), // m_name
                        [1] = dataCache.Get(bitReader.ReadBits(32)), // m_type
                        [2] = new StormGameEventData(bitReader.ReadBlobAsString(7)), // m_data
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SBankValueEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_type
                        [1] = new StormGameEventData(bitReader.ReadBlobAsString(6)), // m_name
                        [2] = new StormGameEventData(bitReader.ReadBlobAsString(12)), // m_data
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SBankSignatureEvent:
                    StormGameEventData[] signatureArray = new StormGameEventData[bitReader.ReadBits(5)];
                    for (int i = 0; i < signatureArray.Length; i++)
                    {
                        signatureArray[i] = dataCache.Get(bitReader.ReadBits(8));
                    }

                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = new StormGameEventData(signatureArray), // m_signature
                        [1] = new StormGameEventData(bitReader.ReadBlobAsString(7)), // m_toonHandle
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SCameraSaveEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(3)), // m_which
                        [1] = new StormGameEventData(new StormDataStructure<StormGameEventData>(2) // m_target
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(16)), // x
                            [1] = dataCache.Get(bitReader.ReadBits(16)), // y
                        }),
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SSaveGameEvent:
                    structure = new StormDataStructure<StormGameEventData>(5)
                    {
                        [0] = new StormGameEventData(bitReader.ReadBlobAsString(11)), // m_fileName
                        [1] = dataCache.Get(bitReader.ReadBoolean()), // m_automatic
                        [2] = dataCache.Get(bitReader.ReadBoolean()), // m_overwrite
                        [3] = new StormGameEventData(bitReader.ReadBlobAsString(8)), // m_name
                        [4] = new StormGameEventData(bitReader.ReadBlobAsString(10)), // m_description
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SCommandManagerResetEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_sequence
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SGameCheatEvent:
                    StormDataStructure<StormGameEventData>? targetChoice = null;

                    switch (bitReader.ReadBits(2))
                    {
                        case 0: // None
                            break;
                        case 1: // TargetPoint
                            targetChoice = PointXYZStucture(ref bitReader, dataCache);

                            break;
                        case 2: // TargetUnit
                            targetChoice = new StormDataStructure<StormGameEventData>(7)
                            {
                                [0] = dataCache.Get(bitReader.ReadBits(16)), // m_targetUnitFlags
                                [1] = dataCache.Get(bitReader.ReadBits(8)), // m_timer
                                [2] = dataCache.Get(bitReader.ReadBits(32)), // m_tag
                                [3] = dataCache.Get(bitReader.ReadBits(16)), // m_snapshotUnitLink
                            };

                            if (bitReader.ReadBoolean()) // m_snapshotControlPlayerId
                                targetChoice[4] = dataCache.Get(bitReader.ReadBits(4));
                            if (bitReader.ReadBoolean()) // m_snapshotUpkeepPlayerId
                                targetChoice[5] = dataCache.Get(bitReader.ReadBits(4));

                            // m_snapshotPoint
                            targetChoice[6] = new StormGameEventData(PointXYZStucture(ref bitReader, dataCache));

                            break;
                        default:
                            throw new NotImplementedException();
                    }

                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = new StormGameEventData(new StormDataStructure<StormGameEventData>(4) // m_data
                        {
                            [0] = new StormGameEventData(targetChoice), // m_target
                            [1] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_time
                            [2] = new StormGameEventData(bitReader.ReadBlobAsString(10)), // m_verb
                            [3] = new StormGameEventData(bitReader.ReadBlobAsString(10)), // m_arguments
                        }),
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SCmdEvent:
                    if (replay.ReplayBuild < 33684)
                        structure = new StormDataStructure<StormGameEventData>(5);
                    else if (replay.ReplayBuild < 44256)
                        structure = new StormDataStructure<StormGameEventData>(6);
                    else
                        structure = new StormDataStructure<StormGameEventData>(7);

                    structure[0] = dataCache.Get(bitReader.ReadBits(GetCmdFlagsBitCount(replay))); // m_cmdFlags

                    // m_abil
                    if (bitReader.ReadBoolean())
                    {
                        StormDataStructure<StormGameEventData> abilStructure = new(3)
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(16)), // m_abilLink
                            [1] = dataCache.Get(bitReader.ReadBits(5)), // m_abilCmdIndex
                        };

                        // m_abilCmdData
                        if (bitReader.ReadBoolean())
                            abilStructure[2] = dataCache.Get(bitReader.ReadBits(8));

                        structure[1] = new StormGameEventData(abilStructure);
                    }

                    // m_data
                    StormDataStructure<StormGameEventData>? dataChoice;

                    switch (bitReader.ReadBits(2))
                    {
                        case 0: // None
                            dataChoice = null;
                            structure[2] = new StormGameEventData(dataChoice);
                            break;
                        case 1: // TargetPoint
                            dataChoice = PointXYZStucture(ref bitReader, dataCache);
                            structure[2] = new StormGameEventData(dataChoice);

                            break;
                        case 2: // TargetUnit
                            dataChoice = new StormDataStructure<StormGameEventData>(7)
                            {
                                [0] = dataCache.Get(bitReader.ReadBits(16)), // m_targetUnitFlags
                                [1] = dataCache.Get(bitReader.ReadBits(8)), // m_timer
                                [2] = dataCache.Get(bitReader.ReadBits(32)), // m_tag
                                [3] = dataCache.Get(bitReader.ReadBits(16)), // m_snapshotUnitLink
                            };

                            // m_snapshotControlPlayerId
                            if (bitReader.ReadBoolean())
                                dataChoice[4] = dataCache.Get(bitReader.ReadBits(4));

                            // m_snapshotUpkeepPlayerId
                            if (bitReader.ReadBoolean())
                                dataChoice[5] = dataCache.Get(bitReader.ReadBits(4));

                            dataChoice[6] = new StormGameEventData(PointXYZStucture(ref bitReader, dataCache)); // m_snapshotPoint
                            structure[2] = new StormGameEventData(dataChoice);
                            break;
                        case 3: // Data
                            structure[2] = dataCache.Get(bitReader.ReadBits(32));
                            break;
                        default:
                            throw new NotImplementedException();
                    }

                    // m_vector
                    if (replay.ReplayBuild >= 44256 && bitReader.ReadBoolean())
                        structure[3] = new StormGameEventData(PointXYZStucture(ref bitReader, dataCache));

                    // m_sequence
                    if (replay.ReplayBuild >= 33684 && replay.ReplayBuild < 44256)
                        structure[3] = dataCache.Get(bitReader.ReadBits(32) + 1);
                    else if (replay.ReplayBuild >= 33684)
                        structure[4] = dataCache.Get(bitReader.ReadBits(32) + 1);

                    // m_otherUnit
                    if (bitReader.ReadBoolean())
                    {
                        if (replay.ReplayBuild < 33684)
                            structure[3] = dataCache.Get(bitReader.ReadBits(32));
                        else if (replay.ReplayBuild < 44256)
                            structure[4] = dataCache.Get(bitReader.ReadBits(32));
                        else
                            structure[5] = dataCache.Get(bitReader.ReadBits(32));
                    }

                    // m_unitGroup
                    if (bitReader.ReadBoolean())
                    {
                        if (replay.ReplayBuild < 33684)
                            structure[4] = dataCache.Get(bitReader.ReadBits(32));
                        if (replay.ReplayBuild < 44256)
                            structure[5] = dataCache.Get(bitReader.ReadBits(32));
                        else
                            structure[6] = dataCache.Get(bitReader.ReadBits(32));
                    }

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));

                    if (player is not null && structure[1]?.Structure is StormDataStructure<StormGameEventData> abil)
                        AddPlayerAbilityCommand(player, abil[0].UnsignedInteger32!.Value, abil[1].UnsignedInteger32!.Value, timeStamp);

                    break;
                case StormGameEventType.SSelectionDeltaEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(4)), // m_controlGroupId
                        [1] = new StormGameEventData(new StormDataStructure<StormGameEventData>(4)), // m_delta
                    };

                    // m_subgroupIndex
                    if (replay.ReplayVersion.Major < 2)
                        structure[1].Structure![0] = dataCache.Get(bitReader.ReadBits(9));
                    else
                        structure[1].Structure![0] = dataCache.Get(bitReader.ReadBits(5));

                    structure[1].Structure![1] = MaskChoice(replay, ref bitReader, dataCache); // m_removeMask

                    // m_addSubgroups
                    StormGameEventData[] addSubgroupsArray;

                    if (replay.ReplayVersion.Major < 2)
                        addSubgroupsArray = new StormGameEventData[bitReader.ReadBits(9)];
                    else
                        addSubgroupsArray = new StormGameEventData[bitReader.ReadBits(6)];

                    for (int i = 0; i < addSubgroupsArray.Length; i++)
                    {
                        StormDataStructure<StormGameEventData> subGroupStructure = new(4)
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(16)), // m_unitLink
                            [1] = dataCache.Get(bitReader.ReadBits(8)), // m_subgroupPriority
                            [2] = dataCache.Get(bitReader.ReadBits(8)), // m_intraSubgroupPriority
                        };

                        // m_count
                        if (replay.ReplayVersion.Major < 2)
                            subGroupStructure[3] = dataCache.Get(bitReader.ReadBits(9));
                        else
                            subGroupStructure[3] = dataCache.Get(bitReader.ReadBits(6));

                        addSubgroupsArray[i] = new StormGameEventData(subGroupStructure);
                    }

                    structure[1].Structure![2] = new StormGameEventData(addSubgroupsArray);

                    // m_addUnitTags
                    StormGameEventData[] addUnitTagsArray;

                    if (replay.ReplayVersion.Major < 2)
                        addUnitTagsArray = new StormGameEventData[bitReader.ReadBits(9)];
                    else
                        addUnitTagsArray = new StormGameEventData[bitReader.ReadBits(6)];

                    for (int i = 0; i < addUnitTagsArray.Length; i++)
                    {
                        addUnitTagsArray[i] = dataCache.Get(bitReader.ReadBits(32));
                    }

                    structure[1].Structure![3] = new StormGameEventData(addUnitTagsArray);

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SControlGroupUpdateEvent:
                    structure = new StormDataStructure<StormGameEventData>(3)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(4)), // m_controlGroupIndex
                    };

                    // m_controlGroupUpdate
                    if (replay.ReplayBuild < 37069)
                        structure[1] = dataCache.Get(bitReader.ReadBits(2));
                    else
                        structure[1] = dataCache.Get(bitReader.ReadBits(3));

                    structure[2] = MaskChoice(replay, ref bitReader, dataCache); // m_mask

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SSelectionSyncCheckEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(4)), // m_controlGroupId
                    };

                    StormDataStructure<StormGameEventData> selectionSyncDataStructure = new(6); // m_selectionSyncData

                    if (replay.ReplayVersion.Major < 2)
                    {
                        selectionSyncDataStructure[0] = dataCache.Get(bitReader.ReadBits(9)); // m_count
                        selectionSyncDataStructure[1] = dataCache.Get(bitReader.ReadBits(9)); // m_subgroupCount
                        selectionSyncDataStructure[2] = dataCache.Get(bitReader.ReadBits(9)); // m_activeSubgroupIndex
                    }
                    else
                    {
                        selectionSyncDataStructure[0] = dataCache.Get(bitReader.ReadBits(6)); // m_count
                        selectionSyncDataStructure[1] = dataCache.Get(bitReader.ReadBits(6)); // m_subgroupCount
                        selectionSyncDataStructure[2] = dataCache.Get(bitReader.ReadBits(5)); // m_activeSubgroupIndex
                    }

                    selectionSyncDataStructure[3] = dataCache.Get(bitReader.ReadBits(32)); // m_unitTagsChecksum
                    selectionSyncDataStructure[4] = dataCache.Get(bitReader.ReadBits(32)); // m_subgroupIndicesChecksum
                    selectionSyncDataStructure[5] = dataCache.Get(bitReader.ReadBits(32)); // m_subgroupsChecksum

                    structure[1] = new StormGameEventData(selectionSyncDataStructure);

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerChatMessageEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = new StormGameEventData(bitReader.ReadBlobAsString(10)), // m_chatMessage
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));

                    replay.ChatMessageEventInternal.Add(new ChatMessage()
                    {
                        MessageTarget = StormMessageTarget.Unknown,
                        MessageEventType = StormMessageEventType.SChatMessage,
                        MessageSender = gameEvent.MessageSender,
                        Text = gameEvent.Data!.Structure![0]!.Blob!,
                        Timestamp = gameEvent.Timestamp,
                    });

                    break;
                case StormGameEventType.SDynamicButtonSwapEvent:
                    structure = new StormDataStructure<StormGameEventData>(3)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_unitTag
                        [1] = dataCache.Get(bitReader.ReadBits(8)), // m_buttonSlotA
                        [2] = dataCache.Get(bitReader.ReadBits(8)), // m_buttonSlotB
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SSetAbsoluteGameSpeedEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(3)), // m_speed
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SAddAbsoluteGameSpeedEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(8) - 128)), // m_delta
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerPingEvent:
                    structure = new StormDataStructure<StormGameEventData>(4)
                    {
                        [0] = new StormGameEventData(new StormDataStructure<StormGameEventData>(2) // m_point
                        {
                            [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // x
                            [1] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // y
                        }),
                        [1] = dataCache.Get(bitReader.ReadBits(32)), // m_unit
                        [2] = dataCache.Get(bitReader.ReadBoolean()), // m_pingedMinimap
                        [3] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_option
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SBroadcastCheatEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = new StormGameEventData(bitReader.ReadBlobAsString(10)), // m_verb
                        [1] = new StormGameEventData(bitReader.ReadBlobAsString(10)), // m_arguments
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SAllianceEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_alliance
                        [1] = dataCache.Get(bitReader.ReadBits(32)), // m_control
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SUnitClickEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_unitTag
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SUnitHighlightEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_unitTag
                        [1] = dataCache.Get(bitReader.ReadBits(8)), // m_flags
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerReplySelectedEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_conversationId
                        [1] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_replyId
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SHijackReplayGameEvent:
                    structure = new StormDataStructure<StormGameEventData>(2);

                    // m_userInfos
                    StormGameEventData[] userInfosArray = new StormGameEventData[bitReader.ReadBits(5)];
                    for (int i = 0; i < userInfosArray.Length; i++)
                    {
                        userInfosArray[i] = new StormGameEventData(new StormDataStructure<StormGameEventData>(6)
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(4)), // m_gameUserId
                            [1] = dataCache.Get(bitReader.ReadBits(2)), // m_observe
                            [2] = new StormGameEventData(bitReader.ReadBlobAsString(8)), // m_name
                        });

                        // m_toonHandle
                        if (bitReader.ReadBoolean())
                        {
                            userInfosArray[i].Structure![3] = new StormGameEventData(bitReader.ReadBlobAsString(7));
                        }

                        // m_clanTag
                        if (bitReader.ReadBoolean())
                        {
                            userInfosArray[i].Structure![4] = new StormGameEventData(bitReader.ReadBlobAsString(8));
                        }

                        // m_clanLogo
                        if (bitReader.ReadBoolean())
                        {
                            userInfosArray[i].Structure![5] = new StormGameEventData(bitReader.ReadStringFromAlignedBytes(40));
                        }
                    }

                    structure[0] = new StormGameEventData(userInfosArray);
                    structure[1] = dataCache.Get(bitReader.ReadBits(1)); // m_method

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerSoundLengthQueryEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_soundHash
                        [1] = dataCache.Get(bitReader.ReadBits(32)), // m_length
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerSoundOffsetEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_sound
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerTransmissionOffsetEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_transmissionId
                        [1] = dataCache.Get(bitReader.ReadBits(32)), // m_thread
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerTransmissionCompleteEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_transmissionId
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SCameraUpdateEvent:
                    structure = new StormDataStructure<StormGameEventData>(6);

                    // m_target
                    if (bitReader.ReadBoolean())
                    {
                        structure[0] = new StormGameEventData(new StormDataStructure<StormGameEventData>(2)
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(16)), // x
                            [1] = dataCache.Get(bitReader.ReadBits(16)), // y
                        });
                    }

                    // m_distance
                    if (bitReader.ReadBoolean())
                    {
                        structure[1] = dataCache.Get(bitReader.ReadBits(16));
                    }

                    // m_pitch
                    if (bitReader.ReadBoolean())
                    {
                        structure[2] = dataCache.Get(bitReader.ReadBits(16));
                    }

                    // m_yaw
                    if (bitReader.ReadBoolean())
                    {
                        structure[3] = dataCache.Get(bitReader.ReadBits(16));
                    }

                    // m_reason
                    if (bitReader.ReadBoolean())
                    {
                        structure[4] = dataCache.Get((int)(bitReader.ReadBits(8) - 128));
                    }

                    structure[5] = dataCache.Get(bitReader.ReadBoolean()); // m_follow

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));

                    if (player is not null)
                        player.LastCameraUpdateEvent = timeStamp;

                    break;
                case StormGameEventType.STriggerDialogControlEvent:
                    structure = new StormDataStructure<StormGameEventData>(3)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_controlId
                        [1] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_eventType
                    };

                    // m_eventData
                    switch (bitReader.ReadBits(3))
                    {
                        case 0: // None
                            structure[2] = new StormGameEventData(structure: null);
                            break;
                        case 1: // Checked
                            structure[2] = dataCache.Get(bitReader.ReadBoolean());
                            break;
                        case 2: // ValueChanged
                            structure[2] = dataCache.Get(bitReader.ReadBits(32));
                            break;
                        case 3: // SelectionChanged
                            structure[2] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648));
                            break;
                        case 4: // TextChanged
                            structure[2] = new StormGameEventData(bitReader.ReadBlobAsString(11));
                            break;
                        case 5: // MouseButton (old), MouseEvent
                            if (replay.ReplayBuild == 57547 || replay.ReplayBuild > 57589)
                            {
                                structure[2] = new StormGameEventData(new StormDataStructure<StormGameEventData>(2) // MouseEvent
                                {
                                    [0] = dataCache.Get(bitReader.ReadBits(16)), // m_button
                                    [1] = dataCache.Get(bitReader.ReadBits(16)), // m_metaKeyFlags
                                });
                            }
                            else
                            {
                                // MouseButton
                                structure[2] = dataCache.Get(bitReader.ReadBits(32));
                            }

                            break;
                        default:
                            throw new NotImplementedException();
                    }

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerSoundLengthSyncEvent:
                    StormGameEventData[] soundHashArray = new StormGameEventData[bitReader.ReadBits(7)];
                    for (int i = 0; i < soundHashArray.Length; i++)
                        soundHashArray[i] = dataCache.Get(bitReader.ReadBits(32));

                    StormGameEventData[] mlengthArray = new StormGameEventData[bitReader.ReadBits(7)];
                    for (int i = 0; i < mlengthArray.Length; i++)
                        mlengthArray[i] = dataCache.Get(bitReader.ReadBits(32));

                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = new StormGameEventData(new StormDataStructure<StormGameEventData>(2) // m_syncInfo
                        {
                            [0] = new StormGameEventData(soundHashArray), // m_soundHash
                            [1] = new StormGameEventData(mlengthArray), // m_length
                        }),
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerConversationSkippedEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(1)), // m_skipType
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerMouseClickedEvent:
                    structure = new StormDataStructure<StormGameEventData>(5)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_button
                        [1] = dataCache.Get(bitReader.ReadBoolean()), // m_down
                        [2] = new StormGameEventData(new StormDataStructure<StormGameEventData>(2) // m_posUI
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(11)), // x
                            [1] = dataCache.Get(bitReader.ReadBits(11)), // y
                        }),
                        [3] = new StormGameEventData(new StormDataStructure<StormGameEventData>(3) // m_posWorld
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(20)), // x
                            [1] = dataCache.Get(bitReader.ReadBits(20)), // y
                            [2] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // z
                        }),
                        [4] = dataCache.Get((int)(bitReader.ReadBits(8) - 128)), // m_flags
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerMouseMovedEvent:
                    structure = new StormDataStructure<StormGameEventData>(3)
                    {
                        [0] = new StormGameEventData(new StormDataStructure<StormGameEventData>(2) // m_posUI
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(11)), // x
                            [1] = dataCache.Get(bitReader.ReadBits(11)), // y
                        }),
                        [1] = new StormGameEventData(new StormDataStructure<StormGameEventData>(3) // m_posWorld
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(20)), // x
                            [1] = dataCache.Get(bitReader.ReadBits(20)), // y
                            [2] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // z
                        }),
                        [2] = dataCache.Get((int)(bitReader.ReadBits(8) - 128)), // m_flags
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SAchievementAwardedEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(16)), // m_achievementLink
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerHotkeyPressedEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_hotkey
                        [1] = dataCache.Get(bitReader.ReadBoolean()), // m_down
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerTargetModeUpdateEvent:
                    structure = new StormDataStructure<StormGameEventData>(3)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(16)), // m_abilLink
                        [1] = dataCache.Get(bitReader.ReadBits(5)), // m_abilCmdIndex
                        [2] = dataCache.Get((int)(bitReader.ReadBits(8) - 128)), // m_state
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerSoundtrackDoneEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_soundtrack
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerKeyPressedEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(8) - 128)), // m_key
                        [1] = dataCache.Get((int)(bitReader.ReadBits(8) - 128)), // m_flags
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerMovieFunctionEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = new StormGameEventData(bitReader.ReadBlobAsString(7)), // m_functionName
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerCommandErrorEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_error
                    };

                    // m_abil
                    if (bitReader.ReadBoolean())
                    {
                        structure[1] = new StormGameEventData(new StormDataStructure<StormGameEventData>(3)
                        {
                            [0] = dataCache.Get(bitReader.ReadBits(16)), // m_abilLink
                            [1] = dataCache.Get(bitReader.ReadBits(5)), // m_abilCmdIndex
                        });

                        // m_abilCmdData
                        if (bitReader.ReadBoolean())
                        {
                            structure[1].Structure![2] = dataCache.Get(bitReader.ReadBits(8));
                        }
                    }

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SDecrementGameTimeRemainingEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(19)), // m_decrementMs
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerPortraitLoadedEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_portraitId
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerCustomDialogDismissedEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_result
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerGameMenuItemSelectedEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_gameMenuItemIndex
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerMouseWheelEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(16) - 32768)), // m_wheelSpin
                        [1] = dataCache.Get((int)(bitReader.ReadBits(8) - 128)), // m_flags
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerButtonPressedEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(16)), // m_button
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerCutsceneBookmarkFiredEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_cutsceneId
                        [1] = new StormGameEventData(bitReader.ReadBlobAsString(7)), // m_bookmarkName
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerCutsceneEndSceneFiredEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_cutsceneId
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerCutsceneConversationLineEvent:
                    structure = new StormDataStructure<StormGameEventData>(3)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_cutsceneId
                        [1] = new StormGameEventData(bitReader.ReadBlobAsString(7)), // m_conversationLine
                        [2] = new StormGameEventData(bitReader.ReadBlobAsString(7)), // m_altConversationLine
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerCutsceneConversationLineMissingEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // m_cutsceneId
                        [1] = new StormGameEventData(bitReader.ReadBlobAsString(7)), // m_conversationLine
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SGameUserLeaveEvent:
                    structure = new StormDataStructure<StormGameEventData>(1);

                    // m_leaveReason
                    if (replay.ReplayBuild < 55929)
                        structure[0] = dataCache.Get(bitReader.ReadBits(4));
                    else
                        structure[0] = dataCache.Get(bitReader.ReadBits(5));

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));

                    if (player is not null)
                        AddPlayerDisconnect(player, gameEvent);

                    break;
                case StormGameEventType.SGameUserJoinEvent:
                    structure = new StormDataStructure<StormGameEventData>(7)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(2)), // m_observe
                        [1] = new StormGameEventData(bitReader.ReadBlobAsString(8)), // m_name
                    };

                    // m_toonHandle
                    if (bitReader.ReadBoolean())
                    {
                        structure[2] = new StormGameEventData(bitReader.ReadBlobAsString(7));
                    }

                    // m_clanTag
                    if (bitReader.ReadBoolean())
                    {
                        structure[3] = new StormGameEventData(bitReader.ReadBlobAsString(8));
                    }

                    // m_clanLogo
                    if (bitReader.ReadBoolean())
                    {
                        structure[4] = new StormGameEventData(bitReader.ReadStringFromAlignedBytes(40));
                    }

                    structure[5] = dataCache.Get(bitReader.ReadBoolean()); // m_hijack

                    // m_hijackCloneGameUserId
                    if (bitReader.ReadBoolean())
                    {
                        structure[6] = dataCache.Get(bitReader.ReadBits(4));
                    }

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));

                    if (player is not null)
                        UpdatePlayerDisconnect(player, gameEvent);

                    break;
                case StormGameEventType.SCommandManagerStateEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(2)), // m_state
                    };

                    if (replay.ReplayBuild >= 33684)
                    {
                        // m_sequence
                        if (bitReader.ReadBoolean())
                        {
                            structure[1] = dataCache.Get(bitReader.ReadBits(32) + 1);
                        }
                    }

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SCmdUpdateTargetPointEvent:
                    structure = new StormDataStructure<StormGameEventData>(2);

                    if (replay.ReplayBuild >= 40336)
                    {
                        // m_sequence
                        if (bitReader.ReadBoolean())
                        {
                            structure[0] = dataCache.Get(bitReader.ReadBits(32) + 1);
                        }
                    }

                    if (replay.ReplayBuild >= 40336)
                        structure[1] = new StormGameEventData(PointXYZStucture(ref bitReader, dataCache)); // m_target
                    else
                        structure[0] = new StormGameEventData(PointXYZStucture(ref bitReader, dataCache)); // m_target

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SCmdUpdateTargetUnitEvent:
                    structure = new StormDataStructure<StormGameEventData>(2);

                    if (replay.ReplayBuild >= 40336)
                    {
                        // m_sequence
                        if (bitReader.ReadBoolean())
                        {
                            structure[0] = dataCache.Get(bitReader.ReadBits(32) + 1);
                        }
                    }

                    // m_target
                    StormDataStructure<StormGameEventData> targetStructure = new(7)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(16)), // m_targetUnitFlags
                        [1] = dataCache.Get(bitReader.ReadBits(8)), // m_timer
                        [2] = dataCache.Get(bitReader.ReadBits(32)), // m_tag
                        [3] = dataCache.Get(bitReader.ReadBits(16)), // m_snapshotUnitLink
                    };

                    if (bitReader.ReadBoolean())
                        targetStructure[4] = dataCache.Get(bitReader.ReadBits(4)); // m_snapshotControlPlayerId

                    if (bitReader.ReadBoolean())
                        targetStructure[5] = dataCache.Get(bitReader.ReadBits(4)); // m_snapshotUpkeepPlayerId

                    targetStructure[6] = new StormGameEventData(PointXYZStucture(ref bitReader, dataCache)); // m_snapshotPoint

                    structure[1] = new StormGameEventData(targetStructure);

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerAnimLengthQueryByNameEvent:
                    structure = new StormDataStructure<StormGameEventData>(3)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(16)), // m_queryId
                        [1] = dataCache.Get(bitReader.ReadBits(32)), // m_lengthMs
                        [2] = dataCache.Get(bitReader.ReadBits(32)), // m_finishGameLoop
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerAnimLengthQueryByPropsEvent:
                    structure = new StormDataStructure<StormGameEventData>(2)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(16)), // m_queryId
                        [1] = dataCache.Get(bitReader.ReadBits(32)), // m_lengthMs
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.STriggerAnimOffsetEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(16)), // m_animWaitQueryId
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SCatalogModifyEvent:
                    structure = new StormDataStructure<StormGameEventData>(4)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(8)), // m_catalog
                        [1] = dataCache.Get(bitReader.ReadBits(16)), // m_entry
                        [2] = new StormGameEventData(bitReader.ReadBlobAsString(8)), // m_field
                        [3] = new StormGameEventData(bitReader.ReadBlobAsString(8)), // m_value
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;
                case StormGameEventType.SHeroTalentTreeSelectedEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBits(32)), // m_index
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));

                    if (player is not null)
                        SetPlayerTalent(player, gameEvent);

                    break;
                case StormGameEventType.SHeroTalentTreeSelectionPanelToggledEvent:
                    structure = new StormDataStructure<StormGameEventData>(1)
                    {
                        [0] = dataCache.Get(bitReader.ReadBoolean()), // m_shown
                    };

                    gameEvent = new StormGameEvent(player, timeStamp, gameEventType, new StormGameEventData(structure));
                    break;

                default:
                    throw new NotImplementedException();
            }

            bitReader.AlignToByte();

            if (shouldKeepGameEvents)
                replay.GameEventsInternal.Add(gameEvent);
        }

        // when the last event is a player leaving, that player is the replay owner
        if (lastGameEventType == StormGameEventType.SGameUserLeaveEvent)
        {
            replay.Owner = lastGameEventPlayer;

            foreach (StormPlayer? player in replay.ClientListByUserID)
            {
                if (replay.Owner is null || player is null)
                    continue;

                if (player.ToonHandle == replay.Owner.ToonHandle)
                    player.IsReplayOwner = true;
                else
                    player.IsReplayOwner = false;
            }
        }
    }

    // The most common events (over 90% of them), which are read past without creating their data as it would just be thrown away.
    // Returns false without reading anything if the event has to be parsed. The layouts must match the ones in Parse.
    private static bool TrySkipGameEvent(StormReplay replay, ref BitReader bitReader, StormPlayer? player, TimeSpan timeStamp, StormGameEventType gameEventType)
    {
        switch (gameEventType)
        {
            case StormGameEventType.SCmdEvent when replay.ReplayBuild >= 44256:
                bitReader.ReadBits(GetCmdFlagsBitCount(replay)); // m_cmdFlags

                // m_abil
                if (bitReader.ReadBoolean())
                {
                    uint abilLink = bitReader.ReadBits(16); // m_abilLink
                    uint abilCmdIndex = bitReader.ReadBits(5); // m_abilCmdIndex

                    if (bitReader.ReadBoolean())
                        bitReader.ReadBits(8); // m_abilCmdData

                    if (player is not null)
                        AddPlayerAbilityCommand(player, abilLink, abilCmdIndex, timeStamp);
                }

                // m_data
                switch (bitReader.ReadBits(2))
                {
                    case 1: // TargetPoint
                        SkipPointXYZ(ref bitReader);
                        break;
                    case 2: // TargetUnit
                        SkipTargetUnit(ref bitReader);
                        break;
                    case 3: // Data
                        bitReader.ReadBits(32);
                        break;
                }

                // m_vector
                if (bitReader.ReadBoolean())
                    SkipPointXYZ(ref bitReader);

                bitReader.ReadBits(32); // m_sequence

                if (bitReader.ReadBoolean())
                    bitReader.ReadBits(32); // m_otherUnit

                if (bitReader.ReadBoolean())
                    bitReader.ReadBits(32); // m_unitGroup

                return true;
            case StormGameEventType.SCmdUpdateTargetPointEvent:
                if (replay.ReplayBuild >= 40336 && bitReader.ReadBoolean())
                    bitReader.ReadBits(32); // m_sequence

                SkipPointXYZ(ref bitReader); // m_target

                return true;
            case StormGameEventType.SCommandManagerStateEvent:
                bitReader.ReadBits(2); // m_state

                if (replay.ReplayBuild >= 33684 && bitReader.ReadBoolean())
                    bitReader.ReadBits(32); // m_sequence

                return true;
            case StormGameEventType.SCameraUpdateEvent:
                if (bitReader.ReadBoolean())
                {
                    // m_target
                    bitReader.ReadBits(16); // x
                    bitReader.ReadBits(16); // y
                }

                if (bitReader.ReadBoolean())
                    bitReader.ReadBits(16); // m_distance

                if (bitReader.ReadBoolean())
                    bitReader.ReadBits(16); // m_pitch

                if (bitReader.ReadBoolean())
                    bitReader.ReadBits(16); // m_yaw

                if (bitReader.ReadBoolean())
                    bitReader.ReadBits(8); // m_reason

                bitReader.ReadBoolean(); // m_follow

                if (player is not null)
                    player.LastCameraUpdateEvent = timeStamp;

                return true;
            case StormGameEventType.STriggerKeyPressedEvent:
                bitReader.ReadBits(8); // m_key
                bitReader.ReadBits(8); // m_flags

                return true;
            default:
                return false;
        }
    }

    private static void SkipPointXYZ(ref BitReader bitReader)
    {
        bitReader.ReadBits(20); // x
        bitReader.ReadBits(20); // y
        bitReader.ReadBits(32); // z
    }

    private static void SkipTargetUnit(ref BitReader bitReader)
    {
        bitReader.ReadBits(16); // m_targetUnitFlags
        bitReader.ReadBits(8); // m_timer
        bitReader.ReadBits(32); // m_tag
        bitReader.ReadBits(16); // m_snapshotUnitLink

        if (bitReader.ReadBoolean())
            bitReader.ReadBits(4); // m_snapshotControlPlayerId

        if (bitReader.ReadBoolean())
            bitReader.ReadBits(4); // m_snapshotUpkeepPlayerId

        SkipPointXYZ(ref bitReader); // m_snapshotPoint
    }

    private static int GetCmdFlagsBitCount(StormReplay replay)
    {
        if (replay.ReplayBuild < 33684)
            return 22;
        else if (replay.ReplayBuild < 37117)
            return 23;
        else if (replay.ReplayBuild < 38236 || (replay.ReplayBuild >= 42958 && replay.ReplayBuild < 44256))
            return 24;
        else if (replay.ReplayBuild < 42958 || (replay.ReplayBuild > 45635 && replay.ReplayVersion.Major < 2))
            return 25;
        else if (replay.ReplayBuild <= 45635 || replay.ReplayBuild < 59837 || replay.ReplayBuild == 59988 || replay.ReplayBuild > 62424)
            return 26;
        else if (replay.ReplayBuild < 62833)
            return 27;
        else
            throw new NotImplementedException();
    }

    // ('_choice',[(0,2),{0:('None',86),1:('Mask',52),2:('OneIndices',100),3:('ZeroIndices',100)}]),  #101
    private static StormGameEventData MaskChoice(StormReplay replay, ref BitReader bitReader, StormGameEventDataCache dataCache)
    {
        switch (bitReader.ReadBits(2))
        {
            case 0: // None
                return new StormGameEventData(structure: null);
            case 1: // Mask
                if (replay.ReplayVersion.Major < 2)
                    return new StormGameEventData(bitReader.ReadBitArray(bitReader.ReadBits(9)));
                else
                    return new StormGameEventData(bitReader.ReadBitArray(bitReader.ReadBits(6)));
            case 2: // OneIndices
            case 3: // ZeroIndices
                StormGameEventData[] indicesArray;

                if (replay.ReplayVersion.Major < 2)
                    indicesArray = new StormGameEventData[bitReader.ReadBits(9)];
                else
                    indicesArray = new StormGameEventData[bitReader.ReadBits(6)];

                for (int i = 0; i < indicesArray.Length; i++)
                {
                    if (replay.ReplayVersion.Major < 2)
                        indicesArray[i] = dataCache.Get(bitReader.ReadBits(9));
                    else
                        indicesArray[i] = dataCache.Get(bitReader.ReadBits(5));
                }

                return new StormGameEventData(indicesArray);
            default:
                throw new NotImplementedException();
        }
    }

    // ('_struct',[[('x',87,-3),('y',87,-2),('z',88,-1)]])
    private static StormDataStructure<StormGameEventData> PointXYZStucture(ref BitReader bitReader, StormGameEventDataCache dataCache)
    {
        return new StormDataStructure<StormGameEventData>(3)
        {
            [0] = dataCache.Get(bitReader.ReadBits(20)), // x
            [1] = dataCache.Get(bitReader.ReadBits(20)), // y
            [2] = dataCache.Get((int)(bitReader.ReadBits(32) - 2147483648)), // z
        };
    }

    private static void SetPlayerTalent(StormPlayer player, StormGameEvent gameEvent)
    {
        player.TalentsInternal.Add(new HeroTalent()
        {
            TalentSlotId = (int?)gameEvent.Data!.Structure![0].UnsignedInteger32,
            Timestamp = gameEvent.Timestamp,
        });
    }

    // m_abil of a SCmdEvent: m_abilLink, m_abilCmdIndex, m_abilCmdData (optional)
    private static void AddPlayerAbilityCommand(StormPlayer player, uint abilLink, uint abilCmdIndex, TimeSpan timeStamp)
    {
        player.AbilityCommandsInternal.Add(new AbilityCommand()
        {
            AbilLink = (int)abilLink,
            AbilCmdIndex = (int)abilCmdIndex,
            Timestamp = timeStamp,
        });
    }

    private static void AddPlayerDisconnect(StormPlayer player, StormGameEvent gameEvent)
    {
        player.PlayerDisconnectsInternal.Add(new PlayerDisconnect()
        {
            From = gameEvent.Timestamp,
            LeaveReason = (int?)gameEvent.Data!.Structure![0].UnsignedInteger32,
        });
    }

    private static void UpdatePlayerDisconnect(StormPlayer player, StormGameEvent gameEvent)
    {
        PlayerDisconnect? lastOccurrence = player.PlayerDisconnectsInternal.LastOrDefault();
        if (lastOccurrence is null)
            return;

        lastOccurrence.To = gameEvent.Timestamp;
    }
}
