package com.dahyeok.fullcount;

import android.app.Activity;
import android.os.CancellationSignal;
import androidx.annotation.Keep;
import androidx.core.content.ContextCompat;
import androidx.credentials.CredentialManager;
import androidx.credentials.CredentialManagerCallback;
import androidx.credentials.GetCredentialRequest;
import androidx.credentials.GetCredentialResponse;
import androidx.credentials.exceptions.GetCredentialCancellationException;
import androidx.credentials.exceptions.GetCredentialException;
import com.google.android.libraries.identity.googleid.GetSignInWithGoogleOption;
import com.google.android.libraries.identity.googleid.GoogleIdTokenCredential;
import java.util.concurrent.atomic.AtomicReference;

@Keep
public final class FullCountGoogle {
    private final AtomicReference<String> result = new AtomicReference<>("");
    private final CancellationSignal signal = new CancellationSignal();

    public FullCountGoogle(Activity activity, String clientId) {
        activity.runOnUiThread(() -> {
            try {
                GetCredentialRequest request = new GetCredentialRequest.Builder()
                    .addCredentialOption(new GetSignInWithGoogleOption.Builder(clientId).build())
                    .build();
                CredentialManager.create(activity).getCredentialAsync(activity, request, signal,
                    ContextCompat.getMainExecutor(activity),
                    new CredentialManagerCallback<GetCredentialResponse, GetCredentialException>() {
                        @Override public void onResult(GetCredentialResponse response) {
                            try {
                                result.set(GoogleIdTokenCredential.createFrom(
                                    response.getCredential().getData()).getIdToken());
                            } catch (Exception e) { result.set("failed"); }
                        }
                        @Override public void onError(GetCredentialException e) {
                            result.set(e instanceof GetCredentialCancellationException ? "cancel" : "failed");
                        }
                    });
            } catch (Exception e) { result.set("failed"); }
        });
    }

    public String poll() { return result.getAndSet(""); }
    public void cancel() { signal.cancel(); }
}
