package com.project.rsa.service;

import com.project.rsa.dto.response.RsaResult;

import java.math.BigInteger;
import java.util.Map;

public interface RsaService {
    int gcd (int a, int b);

    int findD (int e, int phi);

    int findE (int phi);

    boolean isPrime (int number);

    RsaResult generateKey (BigInteger p, BigInteger q);

    Map<String, String> generatePrimePair(int bits);

    Map<String, String> sign(String text, BigInteger d, BigInteger n);

    boolean verify(String text, BigInteger signature, BigInteger e, BigInteger n);
}
