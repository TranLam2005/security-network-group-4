package com.project.rsa.dto.response;

import lombok.AllArgsConstructor;
import lombok.Getter;
import lombok.NoArgsConstructor;
import lombok.Setter;

@Getter
@Setter
@AllArgsConstructor
public class VerifyResult {
    private final String hashHex;
    private final String hashNumber;
    private final String verifiedHash;
    private final boolean valid;
}
