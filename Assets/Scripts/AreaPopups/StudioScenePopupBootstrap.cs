using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace VIP.MusicTech.AreaPopups
{
    /// <summary>
    /// Attaches interactive trigger zones and world-space tutorial popups to the real studio objects
    /// in Assets/Scenes/Studio.unity (drum kit, vocal mic, guitars, amps, grand piano, mixing desk, outboard racks, overdub mic).
    /// </summary>
    [DefaultExecutionOrder(-30)]
    public sealed class StudioScenePopupBootstrap : MonoBehaviour
    {
        [SerializeField] private bool buildOnAwake = true;
        [SerializeField] private bool showZoneMarkers = false;
        [SerializeField, Tooltip("Adds EditorFlyController to Main Camera if no fly script is present (for desktop Play Mode testing).")]
        private bool addEditorFlyFallback = false;

        public AreaPopupDirector Director { get; private set; }

        private void Awake()
        {
            if (buildOnAwake) Build();
        }

        [ContextMenu("Rebuild Studio Scene Area Popups")]
        public void Build()
        {
            EnsureEventSystem();
            EnsurePresenceProbe();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(child);
                else DestroyImmediate(child);
            }

            var zonesRoot = new GameObject("Studio Area Zones").transform;
            zonesRoot.SetParent(transform, false);

            var popupsRoot = new GameObject("Studio Area Popups").transform;
            popupsRoot.SetParent(transform, false);

            var specs = BuildStudioSpecs();
            var zones = new List<AreaTriggerZone>();
            var panels = new List<AreaPopupPanel>();

            for (int i = 0; i < specs.Length; i++)
            {
                var spec = specs[i];
                Transform target = FindTargetTransform(spec.TargetNames);
                Vector3 anchorPos = target != null ? target.position : spec.FallbackPosition;

                var zoneGo = showZoneMarkers
                    ? GameObject.CreatePrimitive(PrimitiveType.Cube)
                    : new GameObject(spec.Id + " Zone", typeof(BoxCollider));

                zoneGo.name = spec.Id + " Zone";
                zoneGo.transform.SetParent(zonesRoot, false);
                zoneGo.transform.position = anchorPos + new Vector3(0f, spec.TriggerSize.y * 0.5f, 0f);
                zoneGo.transform.localScale = showZoneMarkers ? spec.TriggerSize : Vector3.one;

                if (showZoneMarkers)
                {
                    var renderer = zoneGo.GetComponent<MeshRenderer>();
                    if (renderer != null) renderer.sharedMaterial = CreateVolumeMaterial();
                }

                var zone = zoneGo.AddComponent<AreaTriggerZone>();
                zone.Configure(
                    spec.Id,
                    spec.Title,
                    spec.Topics[0].Body,
                    showZoneMarkers ? Vector3.one : spec.TriggerSize,
                    enableProximity: true,
                    radius: spec.ProximityRadius);

                var popup = AreaPopupUIFactory.CreateWorldPopup(popupsRoot, spec.Id, anchorPos + spec.PopupOffset);
                popup.SetTopics(spec.Title, spec.Topics);

                zones.Add(zone);
                panels.Add(popup);
            }

            var directorGo = new GameObject("Studio Area Popup Director");
            directorGo.transform.SetParent(transform, false);
            Director = directorGo.AddComponent<AreaPopupDirector>();
            Director.SetZones(zones);
            Director.SetPanels(panels);
            Director.enabled = false;
            Director.enabled = true;
        }

        private void EnsurePresenceProbe()
        {
            if (FindFirstObjectByType<AreaPresenceProbe>() != null) return;

            var camera = Camera.main;
            if (camera == null) return;

            var probe = camera.gameObject.AddComponent<AreaPresenceProbe>();
            probe.EnsurePhysicsBody();

            if (addEditorFlyFallback && camera.GetComponent<EditorFlyController>() == null)
            {
                // Only add if no StudioFlyCamera is already on the camera.
                if (camera.GetComponent("StudioFlyCamera") == null)
                    camera.gameObject.AddComponent<EditorFlyController>();
            }
        }

        private static Transform FindTargetTransform(string[] candidateNames)
        {
            if (candidateNames == null || candidateNames.Length == 0) return null;
            var all = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int c = 0; c < candidateNames.Length; c++)
            {
                string want = candidateNames[c];
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i].name == want) return all[i];
                }
            }
            return null;
        }

        private static Material CreateVolumeMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            var mat = new Material(shader);
            var color = new Color(0.28f, 0.58f, 0.78f, 0.14f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            return mat;
        }

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private static StationSpec[] BuildStudioSpecs()
        {
            return new[]
            {
                new StationSpec(
                    StudioAreaId.DrumKit,
                    "Drum Kit",
                    new[] { "TR_DrumKit" },
                    new Vector3(3f, 0f, -9.6f),
                    new Vector3(3.2f, 2.5f, 3.2f),
                    2.4f,
                    new Vector3(0f, 1.9f, 0f),
                    new[]
                    {
                        new AreaTutorialTopic("Overview", "Acoustic Drum Kit",
                            "The acoustic drum kit is the rhythmic foundation of the tracking room. Select each part above to learn how it contributes to the kit and how engineers mic it."),
                        new AreaTutorialTopic("Kick", "22\" Kick Drum & Pedal",
                            "Provides the low-end punch (50–100 Hz) and beater attack (2–5 kHz). A dynamic kick mic sits near the resonant head port to capture both weight and click."),
                        new AreaTutorialTopic("Snare", "14\" Snare Drum",
                            "Drives the backbeat with snap from the batter head and buzz from the snare wires underneath. Engineers close-mic the top head at a 30–45° angle aimed toward the center."),
                        new AreaTutorialTopic("Toms", "Rack Toms (10\"/12\") & Floor Tom (16\")",
                            "Toms add melodic fills across high, mid, and low pitches. Clip-on dynamic or small-diaphragm mics angled over the rims keep cymbal bleed low."),
                        new AreaTutorialTopic("Cymbals", "Hi-Hat, Crashes & Ride",
                            "Hi-hats keep tight subdivision; crashes accent transitions; the ride sustains groove. Stereo overhead mics above the kit capture cymbals and glue the whole kit together.")
                    }),

                new StationSpec(
                    StudioAreaId.MicBooth,
                    "Vocal Booth & Microphones",
                    new[] { "B_VocalMic", "VocalBooth" },
                    new Vector3(6.75f, 0f, -2.95f),
                    new Vector3(2.6f, 2.5f, 2.6f),
                    2.0f,
                    new Vector3(0f, 1.85f, 0f),
                    new[]
                    {
                        new AreaTutorialTopic("Overview", "Vocal Booth Setup",
                            "Acoustic treatment inside the booth absorbs reflections for a dry, intimate vocal recording. Pick a microphone type above to compare studio mics."),
                        new AreaTutorialTopic("Condenser", "Large-Diaphragm Condenser",
                            "The go-to vocal mic. High sensitivity and extended top-end detail capture breath and nuance. Requires +48V phantom power from the preamp or console."),
                        new AreaTutorialTopic("Dynamic", "Dynamic Microphone",
                            "Rugged moving-coil design that handles very loud sources (snare, guitar amps, aggressive vocals) with minimal room bleed and no phantom power needed."),
                        new AreaTutorialTopic("Ribbon", "Ribbon Microphone",
                            "Uses a thin metal ribbon in a magnetic field for a smooth, vintage high end and natural figure-8 polar pattern. Great on guitar cabs, horns, and warm vocals."),
                        new AreaTutorialTopic("Placement", "Pop Filter & Distance",
                            "Stand 6–10 inches back with a pop filter to tame plosives ('P' and 'B' bursts). Moving closer increases bass via the proximity effect.")
                    }),

                new StationSpec(
                    StudioAreaId.Guitars,
                    "Guitars",
                    new[] { "TR_Guitar_Electric", "TR_Guitar_Acoustic", "TR_GuitarStand_A" },
                    new Vector3(3.6f, 0f, -13.1f),
                    new Vector3(2.6f, 2.4f, 2.4f),
                    2.0f,
                    new Vector3(0f, 1.75f, 0f),
                    new[]
                    {
                        new AreaTutorialTopic("Overview", "Studio Guitars",
                            "Both electric and acoustic guitars live on the tracking floor. Choose a tab above to compare their tone, pickups, and recording techniques."),
                        new AreaTutorialTopic("Electric", "Electric Guitar",
                            "Solid-body guitar routed into an amp or DI box. Single-coil pickups sound bright and crisp; humbuckers deliver thicker, warmer output with less hum."),
                        new AreaTutorialTopic("Acoustic", "Acoustic Guitar",
                            "Resonates through its spruce/mahogany body. Aim a small-diaphragm condenser at the 12th fret (8–12 inches away) for balanced lows and string sparkle—avoid pointing straight at the soundhole."),
                        new AreaTutorialTopic("DI vs Mic", "Direct Injection vs Miking",
                            "Recording a clean DI signal alongside a mic'd amp lets you re-amp the performance later or blend amp sims with the real cabinet.")
                    }),

                new StationSpec(
                    StudioAreaId.GuitarAmps,
                    "Guitar Amplifiers",
                    new[] { "TR_Amp_Cab4x12", "TR_Amp_Combo", "TR_Mic_Amp" },
                    new Vector3(1.6f, 0f, -13.1f),
                    new Vector3(2.8f, 2.4f, 2.6f),
                    2.2f,
                    new Vector3(0f, 1.8f, 0f),
                    new[]
                    {
                        new AreaTutorialTopic("Overview", "Amplifiers & Cabinets",
                            "Guitar amps shape tone through preamp gain, EQ, power-tube saturation, and speaker coloration."),
                        new AreaTutorialTopic("4x12 Stack", "Amp Head & 4x12 Cabinet",
                            "A separate head driving four 12-inch speakers produces tight low end and big projection—classic for rock and heavy rhythm tracks."),
                        new AreaTutorialTopic("Combo", "Combo Amplifier",
                            "Amp and speaker in one open-back enclosure. Great for chimey cleans, edge-of-breakup blues, and compact room ambience."),
                        new AreaTutorialTopic("Miking", "Close-Miking the Speaker",
                            "Place a dynamic mic near the grille: center of the cone is brightest and sharpest; moving toward the edge warms and softens the tone.")
                    }),

                new StationSpec(
                    StudioAreaId.GrandPiano,
                    "Grand Piano",
                    new[] { "GrandPiano (Fixed)", "TR_GrandPiano" },
                    new Vector3(8.6f, 0f, -11f),
                    new Vector3(3.4f, 2.5f, 3.4f),
                    2.5f,
                    new Vector3(0f, 1.95f, 0f),
                    new[]
                    {
                        new AreaTutorialTopic("Overview", "Concert Grand Piano",
                            "An 88-key acoustic grand piano with stereo condenser mics positioned over the strings. Explore the tabs to learn about keys, pedals, and miking."),
                        new AreaTutorialTopic("Keys", "88 Keys & Hammer Action",
                            "Felt hammers strike tensioned steel strings across 7+ octaves (A0 to C8). Velocity directly controls both volume and harmonic brightness."),
                        new AreaTutorialTopic("Pedals", "Sustain, Sostenuto & Una Corda",
                            "Right (Sustain) lifts all dampers; middle (Sostenuto) holds only currently pressed notes; left (Una Corda) shifts hammers for a softer, darker timbre."),
                        new AreaTutorialTopic("Miking", "Lid & Stereo Mic Pair",
                            "Full-stick lid opening gives maximum brilliance. A spaced stereo pair (low strings + high strings) creates a wide, natural piano image.")
                    }),

                new StationSpec(
                    StudioAreaId.MixingBoard,
                    "Control Room & Mixing Desk",
                    new[] { "CR_Desk", "CR_ConsoleMount" },
                    new Vector3(3f, 0f, -3.35f),
                    new Vector3(3.2f, 2.5f, 2.8f),
                    2.3f,
                    new Vector3(0f, 1.85f, 0f),
                    new[]
                    {
                        new AreaTutorialTopic("Overview", "Mixing Console & Sweet Spot",
                            "The control room desk is where recorded tracks are balanced, sculpted, and monitored. Sit in the equilateral triangle between the left and right monitors."),
                        new AreaTutorialTopic("Gain", "Gain Staging & Channel Strips",
                            "Set input gain so signals sit cleanly around -18 dBFS average with healthy headroom—avoiding digital clipping before hitting EQ or compression."),
                        new AreaTutorialTopic("Mix", "Faders, Pan, Mute & Solo",
                            "Faders balance loudness, pan places instruments across the stereo field, Mute silences a track, and Solo isolates it for detailed listening."),
                        new AreaTutorialTopic("Monitors", "Nearfield vs Main Monitors",
                            "Nearfields sit close to minimize room coloration for detailed mixing; large wall-mounted mains check full-range bass and client playback impact.")
                    }),

                new StationSpec(
                    StudioAreaId.EffectsRack,
                    "Outboard Gear Racks",
                    new[] { "CR_Rack_A", "CR_Rack_B" },
                    new Vector3(1.0f, 0f, -3.6f),
                    new Vector3(2.2f, 2.4f, 2.2f),
                    1.9f,
                    new Vector3(0f, 1.75f, 0f),
                    new[]
                    {
                        new AreaTutorialTopic("Overview", "Hardware Outboard Racks",
                            "These sidecar racks hold analog preamps, compressors, equalizers, tube processors, and patchbays wired into the console."),
                        new AreaTutorialTopic("Preamps", "Microphone Preamps",
                            "Boost tiny mic-level signals up to line level (+4 dBu). Transformer and tube preamps add subtle harmonic warmth."),
                        new AreaTutorialTopic("Comp", "Compressors",
                            "Control dynamic range by taming loud peaks and bringing up quiet detail. Key controls: Threshold, Ratio, Attack, Release, and Makeup Gain."),
                        new AreaTutorialTopic("EQ & Patch", "Equalizers & Patchbay",
                            "EQs shape frequency balance (cut mud, add air). The patchbay lets engineers route any mic or track through any rack processor in seconds.")
                    }),

                new StationSpec(
                    StudioAreaId.OverdubMic,
                    "Tracking Room Overdub Mic",
                    new[] { "TR_Mic_Overdub", "TR_CueBox_Vocal" },
                    new Vector3(10.65f, 0f, -7f),
                    new Vector3(2.4f, 2.4f, 2.4f),
                    2.0f,
                    new Vector3(0f, 1.85f, 0f),
                    new[]
                    {
                        new AreaTutorialTopic("Overview", "Live Room Overdub Station",
                            "Used for vocals, acoustic instruments, or percussion when you want more natural room ambience than the dry vocal booth."),
                        new AreaTutorialTopic("Room Sound", "Distance & Room Tone",
                            "Stepping back from the mic blends more of the tracking room's natural reflections into the recording."),
                        new AreaTutorialTopic("Cue Box", "Headphone Cue Mix",
                            "The cue box lets the performer dial their own headphone balance—more click, more vocal, or more rhythm section—without affecting the control room mix.")
                    })
            };
        }

        private readonly struct StationSpec
        {
            public readonly StudioAreaId Id;
            public readonly string Title;
            public readonly string[] TargetNames;
            public readonly Vector3 FallbackPosition;
            public readonly Vector3 TriggerSize;
            public readonly float ProximityRadius;
            public readonly Vector3 PopupOffset;
            public readonly AreaTutorialTopic[] Topics;

            public StationSpec(
                StudioAreaId id,
                string title,
                string[] targetNames,
                Vector3 fallbackPosition,
                Vector3 triggerSize,
                float proximityRadius,
                Vector3 popupOffset,
                AreaTutorialTopic[] topics)
            {
                Id = id;
                Title = title;
                TargetNames = targetNames;
                FallbackPosition = fallbackPosition;
                TriggerSize = triggerSize;
                ProximityRadius = proximityRadius;
                PopupOffset = popupOffset;
                Topics = topics;
            }
        }
    }
}
