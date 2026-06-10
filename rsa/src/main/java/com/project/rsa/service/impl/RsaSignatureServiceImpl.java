package com.project.rsa.service.impl;

import com.project.rsa.dto.response.SignatureResult;
import com.project.rsa.dto.response.VerifyResult;
import com.project.rsa.service.RsaSignatureService;
import org.springframework.stereotype.Service;

import java.math.BigInteger;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;

@Service
public class RsaSignatureServiceImpl implements RsaSignatureService {
    @Override
    public String sha256(String text) {
        try {
            MessageDigest digest = MessageDigest.getInstance("SHA-256");
            byte[] hashBytes = digest.digest(text.getBytes(StandardCharsets.UTF_8));

            StringBuilder hex = new StringBuilder();
            for (byte b : hashBytes) {
                hex.append(String.format("%02x", b));
            }

            return hex.toString();

        } catch (Exception e) {
            throw new RuntimeException("Không thể băm SHA-256.", e);
        }
    }

    @Override
    public VerifyResult verifySignature(String plainText, String signatureText, int e, int n) {
        if (plainText == null || plainText.trim().isEmpty()) {
            throw new IllegalArgumentException("Văn bản cần xác nhận không được để trống.");
        }

        if (signatureText == null || signatureText.trim().isEmpty()) {
            throw new IllegalArgumentException("Chữ ký không được để trống.");
        }

        if (e <= 0 || n <= 0) {
            throw new IllegalArgumentException("Khóa công khai E, N không hợp lệ.");
        }

        String hashHex = sha256(plainText);

        BigInteger hashNumber = new BigInteger(hashHex, 16);
        BigInteger nBig = BigInteger.valueOf(n);
        BigInteger eBig = BigInteger.valueOf(e);

        BigInteger reducedHash = hashNumber.mod(nBig);

        BigInteger signature = new BigInteger(signatureText.trim());
        BigInteger verifiedHash = signature.modPow(eBig, nBig);

        boolean valid = reducedHash.equals(verifiedHash);

        return new VerifyResult(
                hashHex,
                reducedHash.toString(),
                verifiedHash.toString(),
                valid
        );
    }

    @Override
    public SignatureResult signText(String plainText, int d, int n) {
        if (plainText == null || plainText.trim().isEmpty()) {
            throw new IllegalArgumentException("Văn bản cần ký không được để trống.");
        }

        if (d <= 0 || n <= 0) {
            throw new IllegalArgumentException("Khóa bí mật D, N không hợp lệ.");
        }

        String hashHex = sha256(plainText);

        BigInteger hashNumber = new BigInteger(hashHex, 16);
        BigInteger nBig = BigInteger.valueOf(n);
        BigInteger dBig = BigInteger.valueOf(d);

        BigInteger reducedHash = hashNumber.mod(nBig);
        BigInteger signature = reducedHash.modPow(dBig, nBig);

        return new SignatureResult(hashHex, reducedHash.toString(), signature.toString());
    }
}
