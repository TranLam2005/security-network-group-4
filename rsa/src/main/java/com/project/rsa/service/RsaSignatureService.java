package com.project.rsa.service;

import com.project.rsa.dto.response.SignatureResult;
import com.project.rsa.dto.response.VerifyResult;

public interface RsaSignatureService {
    String sha256 (String text);

    VerifyResult verifySignature(String plainText, String signature, int e, int n);

    SignatureResult signText(String plainText, int d, int n);
}
