package com.clinique.medecin.controller;

import com.clinique.medecin.entity.Creneau;
import com.clinique.medecin.entity.Medecin;
import com.clinique.medecin.service.MedecinService;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.bind.annotation.*;

import java.util.List;

@RestController
@RequestMapping("/medecins")
public class MedecinController {

    private final MedecinService service;

    public MedecinController(MedecinService service) {
        this.service = service;
    }

    @GetMapping
    public List<Medecin> getAll() {
        return service.findAll();
    }

    @GetMapping("/{id}")
    public ResponseEntity<Medecin> getById(@PathVariable Long id) {
        return service.findById(id)
                .map(ResponseEntity::ok)
                .orElse(ResponseEntity.notFound().build());
    }

    @PostMapping
    @ResponseStatus(HttpStatus.CREATED)
    public Medecin create(@RequestBody Medecin medecin) {
        return service.save(medecin);
    }

    @GetMapping("/{id}/creneaux")
    public ResponseEntity<List<Creneau>> getCreneaux(@PathVariable Long id) {
        if (!service.existsById(id)) {
            return ResponseEntity.notFound().build();
        }
        return ResponseEntity.ok(service.findCreneauxByMedecinId(id));
    }

    @PostMapping("/{id}/creneaux")
    public ResponseEntity<Creneau> addCreneau(@PathVariable Long id,
                                              @RequestBody Creneau creneau) {
        try {
            Creneau saved = service.addCreneau(id, creneau);
            return ResponseEntity.status(HttpStatus.CREATED).body(saved);
        } catch (RuntimeException e) {
            return ResponseEntity.notFound().build();
        }
    }

    /** Corps de la requête : { "disponible": false } */
    public record Disponibilite(boolean disponible) {
    }

    @PutMapping("/{id}/creneaux/{creneauId}/disponibilite")
    public ResponseEntity<Creneau> setDisponibilite(@PathVariable Long id,
                                                    @PathVariable Long creneauId,
                                                    @RequestBody Disponibilite body) {
        return service.setDisponibilite(id, creneauId, body.disponible())
                .map(ResponseEntity::ok)
                .orElse(ResponseEntity.notFound().build());
    }
}
