# Mobile inactivity timeout

In Mobile Settings → App timeout, choose 30 seconds, 1 minute, 2 minutes (default), 5 minutes, 7 minutes or 10 minutes. The preference is for this phone; Web sign-in and inactivity settings are unchanged.

New native access tokens have a maximum validity of two minutes. Genuine interaction keeps the session renewable at every setting, including 30 seconds and the default. A refresh, data request or foreground transition is not activity. Once inactivity reaches the selected limit, sign out with the inactivity explanation instead of renewing. Show the session-expired explanation when the underlying session is no longer valid.

## Owner device checks

- Select 30 seconds, then use the app repeatedly with pauses shorter than 30 seconds. Keep going past two minutes and verify you’re still signed in. Then stop interacting and verify the 30-second inactivity sign-out.
- Repeat at the two-minute default and 7 or 10 minutes. Verify the Settings choice survives a restart and sign-out, and that merely receiving data or refreshing a token does not restart the timer.
- With the app in the background or the phone locked, let the chosen limit pass. On return, verify the sign-in explanation appears and the app does not immediately sign back in via biometrics.
- Revoke the test refresh session while the app is in use. Check the session-expired explanation is distinct from an inactivity sign-out. Verify Web retains its existing sign-in policy.
