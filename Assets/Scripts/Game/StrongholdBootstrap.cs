using System.Linq;
using Featherguard.Battle.Presentation;
using Featherguard.Core;
using Featherguard.Feedback;
using Featherguard.Meta;
using Featherguard.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Featherguard.Game
{
    public class StrongholdBootstrap : MonoBehaviour
    {
        const float HoldTime = 0.45f;
        const float FlightTime = 0.7f;
        const float DepartRise = 22f;
        const float DepartBack = 16f;
        const float DepartLookAhead = 30f;

        [SerializeField] GameConfig config;
        [SerializeField] Camera sceneCamera;
        [SerializeField] Transform campfire;
        [SerializeField] Transform campView;
        [SerializeField] CampSeat[] seats;

        StrongholdHud hud;
        CampHud campHud;
        HeroRoster roster;
        StrongholdBuildings buildings;
        StrongholdPlace campPlace;
        IScreenGestures gestures;
        CameraFlight flight;
        Pose overview;
        bool inCamp;
        bool fromPreparation;
        bool leaving;
        StrongholdPlace highlighted;

        void Start()
        {
            GameClock.Paused = false;
            DynamicGI.UpdateEnvironment();
            var feedback = gameObject.AddComponent<FeedbackHub>();
            feedback.Init(config.sounds, sceneCamera, null, config.particleMaterial, config.feedback);
            Ui.Sprites = config.ui;
            DebugTools.Install(config);
            overview = new Pose(sceneCamera.transform.position, sceneCamera.transform.rotation);
            gestures = new PointerGestures(HoldTime);
            flight = gameObject.AddComponent<CameraFlight>();
            flight.Init(sceneCamera.transform, FlightTime);

            roster = SavedGame.Roster(config);
            SeatHeroes();
            buildings = SavedGame.Buildings(config);
            foreach (var building in FindObjectsByType<StrongholdBuilding>())
                building.Show(buildings.IsUnlocked(building.Building));

            var places = FindObjectsByType<StrongholdPlace>();
            campPlace = places.FirstOrDefault(p => p.Kind == StrongholdPlaceKind.Camp);
            hud = gameObject.AddComponent<StrongholdHud>();
            hud.Init(() => hud.ComingSoon("Settings"));
            campHud = gameObject.AddComponent<CampHud>();
            campHud.Init(sceneCamera, seats.Select(s => s.LabelAnchor).ToList(), LeaveCamp, () => campHud.ShowStorage(SavedGame.Storage(config), SavedGame.Armoury(config), SavedGame.Wallet(config).Gold), () => campHud.ShowPotions(SavedGame.Potions(config).Owned));
            ShowSeats();
            fromPreparation = SavedGame.World(config).Chosen != null;
            if (fromPreparation) EnterCamp(instant: true);
            else if (SceneTravel.Arrive()) ArriveFromMap();
        }

        Pose Departure()
        {
            var forward = overview.rotation * Vector3.forward;
            var flat = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            var position = overview.position + Vector3.up * DepartRise - flat * DepartBack;
            return new Pose(position, Quaternion.LookRotation(overview.position + flat * DepartLookAhead - position));
        }

        void ArriveFromMap()
        {
            hud.SetOverviewVisible(false);
            flight.Jump(Departure());
            FogCurtain.Create(covering: true).Clear(SceneTravel.ClearTime);
            flight.Fly(overview, () => hud.SetOverviewVisible(true));
        }

        void EmbarkToMap()
        {
            leaving = true;
            FeedbackHub.Ui(SfxId.Rage);
            hud.SetOverviewVisible(false);
            FogCurtain.Create(covering: false).Cover(SceneTravel.CoverTime);
            flight.Fly(Departure(), () => SceneTravel.Load(GameScenes.WorldMap));
        }

        void Update()
        {
            bool idle = !leaving && !flight.Flying && !hud.PanelOpen;
            Highlight(idle && !inCamp && gestures.Hover(out var hover) ? PlaceAt(hover) : null);
            if (!idle) return;
            var gesture = gestures.Read(holds: inCamp);
            switch (gesture.Kind)
            {
                case GestureKind.Hold:
                    HoldInCamp(gesture.Position);
                    return;
                case GestureKind.Tap when inCamp:
                    TapInCamp(gesture.Position);
                    return;
                case GestureKind.Tap:
                    TapInStronghold(gesture.Position);
                    return;
            }
        }

        void HoldInCamp(Vector2 position)
        {
            var seat = SeatAt(position);
            var hero = seat != null ? roster.AtSeat(seat.Index) : null;
            if (hero != null) campHud.ShowDetails(hero, roster.InParty(hero), SavedGame.Armoury(config), SavedGame.Levels(config), SavedGame.Talents(config), ShowSeats);
        }

        void Highlight(StrongholdPlace place)
        {
            if (place == highlighted) return;
            if (highlighted != null) highlighted.SetHighlight(false);
            highlighted = place;
            if (place != null) place.SetHighlight(true);
        }

        StrongholdPlace PlaceAt(Vector2 position)
        {
            if (!Physics.Raycast(sceneCamera.ScreenPointToRay(position), out var hit, 200f)) return null;
            return hit.collider.GetComponentInParent<CampSeat>() != null ? campPlace : hit.collider.GetComponentInParent<StrongholdPlace>();
        }

        void TapInStronghold(Vector2 position)
        {
            if (!Physics.Raycast(sceneCamera.ScreenPointToRay(position), out var hit, 200f)) return;
            if (hit.collider.GetComponentInParent<CampSeat>() != null)
            {
                EnterCamp();
                return;
            }
            var place = hit.collider.GetComponentInParent<StrongholdPlace>();
            if (place != null) Select(place);
        }

        void TapInCamp(Vector2 position)
        {
            var seat = SeatAt(position);
            if (seat == null) return;
            var hero = roster.AtSeat(seat.Index);
            if (hero == null)
            {
                hud.Toast("This seat waits for a hero who has not joined yet");
                return;
            }
            switch (roster.Toggle(hero))
            {
                case PartyChange.PartyFull:
                    hud.Toast("The party is full: take someone out first");
                    return;
                case PartyChange.Added:
                    FeedbackHub.Ui(SfxId.Buff);
                    break;
                default:
                    FeedbackHub.Ui(SfxId.Click);
                    break;
            }
            ShowSeats();
        }

        void Select(StrongholdPlace place)
        {
            place.Pulse();
            if (place.TryGetComponent<StrongholdBuilding>(out var building) && !buildings.IsUnlocked(building.Building))
            {
                hud.Toast($"{place.DisplayName}: in ruins");
                return;
            }
            switch (place.Kind)
            {
                case StrongholdPlaceKind.Camp:
                    EnterCamp();
                    return;
                case StrongholdPlaceKind.WiseWomansHut:
                    OpenWorkshop(WorkshopLook.Hut, SavedGame.Brewery(config));
                    return;
                case StrongholdPlaceKind.Forge:
                    OpenWorkshop(WorkshopLook.Forge, SavedGame.Forge(config));
                    return;
                case StrongholdPlaceKind.Embark when !roster.IsPartyComplete:
                    hud.Toast($"Pick {HeroRoster.PartySize} heroes at the campfire first");
                    return;
                case StrongholdPlaceKind.Embark:
                    EmbarkToMap();
                    return;
                default:
                    hud.ComingSoon(place.DisplayName);
                    return;
            }
        }

        void OpenWorkshop(WorkshopLook look, Workshop workshop)
        {
            FeedbackHub.Ui(SfxId.Whoosh);
            WorkshopView.Build(hud.OpenPanel(look.Title), look, workshop, hud.ClosePanel);
        }

        void EnterCamp(bool instant = false)
        {
            inCamp = true;
            if (campPlace != null) campPlace.GetComponent<Collider>().enabled = false;
            hud.SetOverviewVisible(false);
            ShowSeats();
            var view = new Pose(campView.position, campView.rotation);
            if (instant)
            {
                flight.Jump(view);
                campHud.SetVisible(true);
                return;
            }
            FeedbackHub.Ui(SfxId.Whoosh);
            flight.Fly(view, () => campHud.SetVisible(true));
        }

        void LeaveCamp()
        {
            if (flight.Flying) return;
            FeedbackHub.Ui(SfxId.Whoosh);
            if (fromPreparation)
            {
                leaving = true;
                SceneManager.LoadScene(GameScenes.Preparation);
                return;
            }
            inCamp = false;
            campHud.SetVisible(false);
            if (campPlace != null) campPlace.GetComponent<Collider>().enabled = true;
            ShowSeats();
            flight.Fly(overview, () => hud.SetOverviewVisible(true));
        }

        void SeatHeroes()
        {
            var visuals = new BattleVisuals(config.presentation).Units;
            foreach (var seat in seats)
            {
                var hero = roster.AtSeat(seat.Index);
                if (hero == null) continue;
                var model = UnitModels.Place(visuals.Of(hero), seat.transform, campfire.position - seat.transform.position);
                if (model == null) continue;
                UnitModels.Sit(model);
                seat.Hero = model;
            }
        }

        void ShowSeats()
        {
            foreach (var seat in seats)
            {
                var hero = roster.AtSeat(seat.Index);
                if (seat.Hero != null)
                    seat.Hero.SetActive(inCamp || roster.InParty(hero));
            }
            var levels = SavedGame.Levels(config);
            var talents = SavedGame.Talents(config);
            campHud.Refresh(seats.Select(s => SeatOf(s, levels, talents)).ToList(), roster.Party.Count, HeroRoster.PartySize);
        }

        (string, int, bool, SeatState) SeatOf(CampSeat seat, HeroLevels levels, TalentBook talents)
        {
            var hero = roster.AtSeat(seat.Index);
            if (hero == null) return ("", 0, false, SeatState.Empty);
            return (hero.displayName, levels.Level(hero), talents.Unpicked(hero) > 0, roster.InParty(hero) ? SeatState.InParty : SeatState.Resting);
        }

        CampSeat SeatAt(Vector2 position) =>
            Physics.Raycast(sceneCamera.ScreenPointToRay(position), out var hit, 200f) ? hit.collider.GetComponentInParent<CampSeat>() : null;
    }
}
