// SPDX-FileCopyrightText: 2022 20kdc
// SPDX-FileCopyrightText: 2022 Alex Evgrashin
// SPDX-FileCopyrightText: 2022 Chris V
// SPDX-FileCopyrightText: 2022 Errant
// SPDX-FileCopyrightText: 2022 Jackson
// SPDX-FileCopyrightText: 2022 Justin Trotter
// SPDX-FileCopyrightText: 2022 Júlio César Ueti
// SPDX-FileCopyrightText: 2022 Moony
// SPDX-FileCopyrightText: 2022 Morbo
// SPDX-FileCopyrightText: 2022 Paul Ritter
// SPDX-FileCopyrightText: 2022 Rane
// SPDX-FileCopyrightText: 2022 SpaceManiac
// SPDX-FileCopyrightText: 2022 Veritius
// SPDX-FileCopyrightText: 2022 metalgearsloth
// SPDX-FileCopyrightText: 2022 mirrorcult
// SPDX-FileCopyrightText: 2022 wrexbe
// SPDX-FileCopyrightText: 2023 Checkraze
// SPDX-FileCopyrightText: 2023 Nemanja
// SPDX-FileCopyrightText: 2023 Pieter-Jan Briers
// SPDX-FileCopyrightText: 2023 Slava0135
// SPDX-FileCopyrightText: 2023 Visne
// SPDX-FileCopyrightText: 2023 Vordenburg
// SPDX-FileCopyrightText: 2023 deltanedas
// SPDX-FileCopyrightText: 2023 deltanedas <@deltanedas:kde.org>
// SPDX-FileCopyrightText: 2024 Dvir
// SPDX-FileCopyrightText: 2024 ElectroJr
// SPDX-FileCopyrightText: 2024 Leon Friedrich
// SPDX-FileCopyrightText: 2024 SlamBamActionman
// SPDX-FileCopyrightText: 2024 Vasilis
// SPDX-FileCopyrightText: 2025 Whatstone
// SPDX-FileCopyrightText: 2025 starch
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Radio.EntitySystems;
using Content.Shared.Radio;
using Content.Shared.Salvage;
using Robust.Server.GameObjects;
using Robust.Shared.Configuration;
using Robust.Shared.Random;
using Content.Server.Chat.Managers;
using Content.Server.Gravity;
using Content.Server.Parallax;
using Content.Server.Procedural;
using Content.Server.Shuttles.Systems;
using Content.Server.Station.Systems;
using Content.Shared.Construction.EntitySystems;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;
using Content.Shared.Labels.EntitySystems;
using Robust.Shared.EntitySerialization.Systems;
using Content.Server.Weather; // UNKNOWN
using Content.Shared.Weather; // UNKNOWN

namespace Content.Server.Salvage
{
    public sealed partial class SalvageSystem : SharedSalvageSystem
    {
        [Dependency] private IChatManager _chat = default!;
        [Dependency] private IConfigurationManager _configurationManager = default!;
        [Dependency] private IGameTiming _timing = default!;
        [Dependency] private IRobustRandom _random = default!;
        [Dependency] private AnchorableSystem _anchorable = default!;
        [Dependency] private BiomeSystem _biome = default!;
        [Dependency] private DungeonSystem _dungeon = default!;
        [Dependency] private GravitySystem _gravity = default!;
        [Dependency] private LabelSystem _labelSystem = default!;
        [Dependency] private MapLoaderSystem _loader = default!;
        [Dependency] private MetaDataSystem _metaData = default!;
        [Dependency] private RadioSystem _radioSystem = default!;
        [Dependency] private SharedAudioSystem _audio = default!;
        [Dependency] private SharedTransformSystem _transform = default!;
        [Dependency] private SharedMapSystem _mapSystem = default!;
        [Dependency] private ShuttleSystem _shuttle = default!;
        [Dependency] private ShuttleConsoleSystem _shuttleConsoles = default!;
        [Dependency] private ServerStationSystem _station = default!;
        [Dependency] private UserInterfaceSystem _ui = default!;
        [Dependency] private EntityQuery<MapGridComponent> _gridQuery = default!;
        [Dependency] private readonly WeatherSystem _weather = default!; // UNKNOWN

        public override void Initialize()
        {
            base.Initialize();

            InitializeExpeditions();
            InitializeMagnet();
            InitializeRunner();
        }

        // Frontier
        public override void Shutdown()
        {
            ShutdownExpeditions();
            base.Shutdown();
        }
        // End Frontier

        private void Report(EntityUid source, string channelName, string messageKey, params (string, object)[] args)
        {
            var message = args.Length == 0 ? Loc.GetString(messageKey) : Loc.GetString(messageKey, args);
            var channel = ProtoMan.Index<RadioChannelPrototype>(channelName);
            _radioSystem.SendRadioMessage(source, message, channel, source);
        }

        public override void Update(float frameTime)
        {
            UpdateExpeditions();
            UpdateMagnet();
            UpdateRunner();
        }
    }
}

