using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Animation;
using Android.Graphics;
using Android.Media;
using Android.OS;
using Android.Views;
using Android.Widget;
using Java.Lang;

namespace calvarina
{
    /// <summary>
    /// Schermata di avvio nativa: fucile che fa un giro di 360°, poi spara
    /// (con suono mp3 via MediaPlayer, quindi sempre garantito) e mostra il
    /// buco del proiettile. A fine animazione lancia la vera MainActivity MAUI.
    /// </summary>
    [Activity(
        Theme = "@style/CalvarinaSplashTheme",
        MainLauncher = true,
        NoHistory = true,
        Exported = true,
        LaunchMode = LaunchMode.SingleTop,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class SplashActivity : Activity
    {
        private MediaPlayer? _shotPlayer;
        private ImageView? _rifle;
        private ImageView? _hole;
        private Android.Views.View? _muzzle;
        private readonly Handler _handler = new Handler(Looper.MainLooper);
        private bool _finished;

        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            SetContentView(Resource.Layout.splash_activity);

            _rifle = FindViewById<ImageView>(Resource.Id.rifleImage);
            _hole = FindViewById<ImageView>(Resource.Id.holeImage);
            _muzzle = FindViewById<Android.Views.View>(Resource.Id.muzzleFlash);

            HideSystemBars();
            PlaySequence();
        }

        private void HideSystemBars()
        {
            var decor = Window?.DecorView;
            if (decor == null) return;
            if (Build.VERSION.SdkInt >= BuildVersionCodes.R)
                Window?.SetDecorFitsSystemWindows(false);
            decor.SystemUiVisibility = (StatusBarVisibility)(
                SystemUiFlags.Fullscreen |
                SystemUiFlags.HideNavigation |
                SystemUiFlags.ImmersiveSticky |
                SystemUiFlags.LayoutStable |
                SystemUiFlags.LayoutFullscreen);
        }

        private void PlaySequence()
        {
            if (_rifle == null) { LaunchMain(); return; }

            // 1) Giro di 360° del fucile (~0.8s)
            var spin = ObjectAnimator.OfFloat(_rifle, "rotation", 0f, 360f);
            spin.SetDuration(800);
            spin.Start();

            _handler.PostDelayed(() =>
            {
                // 2) Al termine della rotazione: sparo + suono + lampo
                PlayGunshot();
                if (_muzzle != null) _muzzle.Visibility = ViewStates.Visible;

                // 3) Recoil (scuotimento) breve
                var recoil = ObjectAnimator.OfFloat(_rifle, "rotation", 360f, 350f, 375f, 360f);
                recoil.SetDuration(220);
                var recoilScale = ObjectAnimator.OfFloat(_rifle, "scaleX", 1f, 1.12f, 1f);
                var recoilScaleY = ObjectAnimator.OfFloat(_rifle, "scaleY", 1f, 1.12f, 1f);
                var recoilSet = new AnimatorSet();
                recoilSet.PlayTogether(recoil, recoilScale, recoilScaleY);
                recoilSet.Start();

                _handler.PostDelayed(() =>
                {
                    if (_muzzle != null) _muzzle.Visibility = ViewStates.Gone;
                    ShowHole();
                }, 160);
            }, 800);

            // 4) Dopo l'animazione completa, passa alla MainActivity
            _handler.PostDelayed(() => LaunchMain(), 1750);
        }

        private void ShowHole()
        {
            if (_hole == null) return;
            _hole.Visibility = ViewStates.Visible;
            _hole.Alpha = 0f;
            _hole.Animate()
                .Alpha(1f)
                .SetDuration(200)
                .Start();
        }

        private void PlayGunshot()
        {
            try
            {
                _shotPlayer?.Release();
                _shotPlayer = MediaPlayer.Create(this, Resource.Raw.singolo_colpo_ak);
                if (_shotPlayer == null) return;
                _shotPlayer.Completion += (s, e) => { _shotPlayer?.Release(); _shotPlayer = null; };
                _shotPlayer.Start();
            }
            catch
            {
                // il suono non deve mai bloccare l'avvio dell'app
            }
        }

        private void LaunchMain()
        {
            if (_finished) return;
            _finished = true;

            var intent = new Intent(this, typeof(MainActivity));
            intent.AddFlags(ActivityFlags.NoAnimation);
            StartActivity(intent);
            OverridePendingTransition(0, 0);
            Finish();
        }

        protected override void OnDestroy()
        {
            _shotPlayer?.Release();
            _shotPlayer = null;
            _handler.RemoveCallbacksAndMessages(null);
            base.OnDestroy();
        }
    }
}
