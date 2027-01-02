package com.clinique.apigateway;

import org.springframework.http.HttpStatus;
import org.springframework.web.bind.annotation.PathVariable;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.ResponseStatus;
import org.springframework.web.bind.annotation.RestController;

import java.util.Map;

/** Reponse de repli quand un service ne repond pas ou n'est pas inscrit dans Eureka. */
@RestController
public class FallbackController {

    // Toutes les methodes HTTP : la requete d'origine peut etre un GET, POST, PUT ou DELETE.
    @RequestMapping("/fallback/{service}")
    @ResponseStatus(HttpStatus.SERVICE_UNAVAILABLE)
    public Map<String, String> fallback(@PathVariable String service) {
        return Map.of("message", "Service " + service + " indisponible, réessayez plus tard");
    }
}
