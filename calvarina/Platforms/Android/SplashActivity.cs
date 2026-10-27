using Android.Animation;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Media;
using Android.OS;
using Android.Views;
using Android.Widget;
using View = Android.Views.View;
using calvarina.Platforms.Android.Device;
using calvarina.Services.Settings;

namespace calvarina;

/// <summary>
/// Schermata di avvio nativa: il fucile fa un giro di 360°, poi spara (lampo + suono) e compare
/// il foro del proiettile. A fine animazione lancia la MainActivity MAUI.
/// Il riquadro dell'animazione è abbastanza grande da contenere per intero lampo e foro.
/// </summary>
[Activity(
    Theme = "@style/CalvarinaSplashTheme",
    MainLauncher = true,
    NoHistory = true,
    Exported = true,
    LaunchMode = LaunchMode.SingleTop,
    ScreenOrientation = ScreenOrientation.Portrait,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter(new[] { Intent.ActionMain }, Categories = new[] { Intent.CategoryLauncher })]
public class SplashActivity : Activity
{
    private MediaPlayer? _shotPlayer;
    private ImageView? _rifle;
    private ImageView? _hole;
    private View? _muzzle;
    private readonly Handler _handler = new(Looper.MainLooper!);
    private bool _finished;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        SetContentView(Resource.Layout.splash_activity);
        Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        OnBackPressedDispatcherCompat();

        _rifle = FindViewById<ImageView>(Resource.Id.rifleImage);
        _hole = FindViewById<ImageView>(Resource.Id.holeImage);
        _muzzle = FindViewById<View>(Resource.Id.muzzleFlash);

        SystemBars.Hide(this);
        PlaySequence();
    }

    // Lo splash non si salta con "indietro".
    private void OnBackPressedDispatcherCompat()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0, new NoBackCallback());
    }

#pragma warning disable CS0672, CA1422 // versioni di Android precedenti alla 13
    public override void OnBackPressed() { }
#pragma warning restore CS0672, CA1422

    private void PlaySequence()
    {
        if (_rifle == null) { LaunchMain(); return; }

        // 1) giro di 360° del fucile
        var spin = ObjectAnimator.OfFloat(_rifle, "rotation", 0f, 360f)!;
        spin.SetDuration(800);
        spin.Start();

        _handler.PostDelayed(() =>
        {
            // 2) sparo: suono + lampo + rinculo
            PlayGunshot();
            if (_muzzle != null) _muzzle.Visibility = ViewStates.Visible;

            var recoil = ObjectAnimator.OfFloat(_rifle, "rotation", 360f, 350f, 375f, 360f)!;
            var scaleX = ObjectAnimator.OfFloat(_rifle, "scaleX", 1f, 1.12f, 1f)!;
            var scaleY = ObjectAnimator.OfFloat(_rifle, "scaleY", 1f, 1.12f, 1f)!;
            var set = new AnimatorSet();
            set.SetDuration(220);
            set.PlayTogether(recoil, scaleX, scaleY);
            set.Start();

            _handler.PostDelayed(() =>
            {
                if (_muzzle != null) _muzzle.Visibility = ViewStates.Gone;
                ShowHole();
            }, 160);
        }, 800);

        // 3) fine animazione: si entra nell'app
        _handler.PostDelayed(LaunchMain, 1750);
    }

    private void ShowHole()
    {
        if (_hole == null) return;
        _hole.Visibility = ViewStates.Visible;
        _hole.Alpha = 0f;
        _hole.Animate()?.Alpha(1f).SetDuration(200).Start();
    }

    /// <summary>Lo sparo rispetta l'impostazione "suoni spenti" (letta direttamente: MAUI qui non è ancora avviato).</summary>
    private void PlayGunshot()
    {
        var prefs = GetSharedPreferences(AppPreferences.SharedName, FileCreationMode.Private);
        if (prefs?.GetBoolean(AppPreferences.SoundEnabledKey, true) == false) return;
        try
        {
            _shotPlayer = MediaPlayer.Create(this, Resource.Raw.singolo_colpo_ak);
            if (_shotPlayer == null) return;
            _shotPlayer.Completion += (_, _) => { _shotPlayer?.Release(); _shotPlayer = null; };
            _shotPlayer.Start();
        }
        catch (Exception) { /* il suono non deve mai bloccare l'avvio */ }
    }

    private void LaunchMain()
    {
        if (_finished) return;
        _finished = true;
        var intent = new Intent(this, typeof(MainActivity));
        intent.AddFlags(ActivityFlags.NoAnimation);
        StartActivity(intent);
#pragma warning disable CA1422
        OverridePendingTransition(0, 0);
#pragma warning restore CA1422
        Finish();
    }

    protected override void OnDestroy()
    {
        _shotPlayer?.Release();
        _shotPlayer = null;
        _handler.RemoveCallbacksAndMessages(null);
        base.OnDestroy();
    }

    private sealed class NoBackCallback : Java.Lang.Object, global::Android.Window.IOnBackInvokedCallback
    {
        public void OnBackInvoked() { }
    }
}
