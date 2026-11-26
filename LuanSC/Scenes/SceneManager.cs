using LuanSC.Data.Audio;
using LuanSC.Scenes.Transitions;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Scenes
{
    public partial class SceneManager
    {
        // what happens to the scene being left once the next one is on screen
        private enum SceneExit
        {
            DISPOSE,      // PopScene: it's finished, the one below takes over
            SUSPEND,      // PushScene: kept on the stack to come back to
            DISPOSE_ALL   // ChangeScene: it and everything on the stack, there's nothing to go back to
        }

        private Scene currentScene { get; set; }
        private Func<SceneManager, Scene> pendingScene;
        private SceneExit pendingExit;
        private bool pendingFadeInMusic;

        // scenes to go back to, most recent on top. Not on screen, so they don't update or draw until they're popped
        private readonly Stack<Scene> suspended = new();

        public SceneManager()
        {
            transitionOverlay = CreateTransitionOverlay();

            // runs after input and Update, so no scene code is on the stack when the switch happens
            Game.Instance.FrameUpdate += (sender, host) => UpdateTransition(host.UpdateFrameDelta);
            Game.Instance.FrameUpdate += (sender, host) => MusicPlayer.Update(host.UpdateFrameDelta);
        }

        // MUSIC ON A SCENE SWITCH
        //
        // The new scene's Music and MusicLayers say what plays, see Scene. When the switch reaches its midpoint:
        //  - Same track as now: it carries on, only its layers fade to the new count. fadeInMusic does nothing.
        //  - A different track: the old one fades out over 0.3 seconds, then the new one starts.
        //      fadeInMusic false (the default): the new track starts at full volume.
        //      fadeInMusic true: the new track starts silent and fades in over MusicPlayer.FADE_IN_SECONDS.
        //
        // Give it by name, a bare true doesn't say what it does:
        //     manager.ChangeScene(m => new Menu(m), fadeInMusic: true);
        //     manager.PushScene(m => new CombatScene(m, settings), new WipeTransition(), fadeInMusic: true);
        //     manager.PopScene(fadeInMusic: true);
        //
        // It's set for each call, so the caller decides for each pair of scenes. A request that is ignored
        // (during a transition, or PopScene with nothing to go back to) ignores fadeInMusic too.

        /// <summary>
        /// Hides the current scene, switches to the new one and reveals it. The old scene and the stack are disposed, so PopScene has nothing to go back to.
        /// Safe to call from the old scene's own input handlers. Requests during a transition are ignored.
        /// </summary>
        /// <param name="sceneTransition">How it looks. Null is the default FadeTransition.</param>
        /// <param name="fadeInMusic">True fades the new scene's track in, if it's a different track. See MUSIC ON A SCENE SWITCH.</param>
        public void ChangeScene(Func<SceneManager, Scene> factory, ISceneTransition sceneTransition = null, bool fadeInMusic = false)
            => StartSwitch(factory, SceneExit.DISPOSE_ALL, sceneTransition, fadeInMusic);

        /// <summary>
        /// Like ChangeScene, but keeps the current scene as it is so PopScene can come back to it.
        /// </summary>
        /// <param name="sceneTransition">How it looks. Null is the default FadeTransition.</param>
        /// <param name="fadeInMusic">True fades the new scene's track in, if it's a different track. See MUSIC ON A SCENE SWITCH.</param>
        public void PushScene(Func<SceneManager, Scene> factory, ISceneTransition sceneTransition = null, bool fadeInMusic = false)
            => StartSwitch(factory, SceneExit.SUSPEND, sceneTransition, fadeInMusic);

        /// <summary>
        /// Disposes the current scene and goes back to the one it was pushed from, in the state it was left.
        /// Does nothing if there's nothing to go back to.
        /// </summary>
        /// <param name="sceneTransition">How it looks. Null is the default FadeTransition.</param>
        /// <param name="fadeInMusic">True fades the track of the scene below in, if it's a different track. See MUSIC ON A SCENE SWITCH.</param>
        public void PopScene(ISceneTransition sceneTransition = null, bool fadeInMusic = false)
        {
            if (suspended.Count == 0) return;

            StartSwitch(_ => suspended.Pop(), SceneExit.DISPOSE, sceneTransition, fadeInMusic);
        }

        private void StartSwitch(Func<SceneManager, Scene> factory, SceneExit exit, ISceneTransition sceneTransition, bool fadeInMusic)
        {
            if (factory == null) return;
            if (transition != Transition.NONE) return;

            pendingScene = factory;
            pendingExit = exit;
            pendingFadeInMusic = fadeInMusic;
            activeTransition = sceneTransition ?? new FadeTransition();

            // the first scene at startup, there's nothing on screen to fade out
            if (currentScene is null)
            {
                SwapScene();
                return;
            }

            currentScene.IsPaused = true;
            CoverScene(currentScene);
            StartFade(Transition.FADE_OUT);
        }

        private void SwapScene()
        {
            // cleared first so a factory that throws doesn't run again
            Func<SceneManager, Scene> factory = pendingScene;
            pendingScene = null;

            Scene previous = currentScene;

            currentScene = factory(this);
            currentScene.IsPaused = true;
            Game.Instance.Screen = currentScene;

            // also takes the overlay off the old scene before it gets disposed
            CoverScene(currentScene);
            activeTransition.Draw(transitionOverlay, 1f, false);
            StartFade(Transition.FADE_IN);

            // this runs after Screen.Update, so the new scene would be drawn before it ever updated.
            // Controls paint themselves in Update and drawing clears their dirty flag, so they'd stay blank until something dirtied them again.
            currentScene.Update(Game.Instance.UpdateFrameDelta);

            // covers pushed and popped scenes too. The same track carries on, only its layers change
            MusicPlayer.Play(currentScene.Music, currentScene.MusicLayers, pendingFadeInMusic);

            // When the current scene is unloaded i am assuming that it goes out of scope enough for the gc to kill it
            // otherwise i will be very, very pissed off.
            // Anything it subscribed to would keep it alive, so let it clean up. Only after the new scene built successfully,
            // which also means the old one hears any combat events the new one publishes while it builds. Its feed is about to go anyway.
            LeaveScene(previous);
        }

        private void LeaveScene(Scene previous)
        {
            if (previous is null) return;

            switch (pendingExit)
            {
                case SceneExit.SUSPEND:
                    // it's off screen now, the mouse shouldn't keep treating it as the last object it was over
                    GameHost.Instance.Mouse.ClearLastMouseScreenObject();
                    suspended.Push(previous);
                    break;

                case SceneExit.DISPOSE:
                    previous.Dispose();
                    break;

                case SceneExit.DISPOSE_ALL:
                    previous.Dispose();
                    while (suspended.Count > 0)
                        suspended.Pop().Dispose();
                    break;
            }
        }
    }
}
